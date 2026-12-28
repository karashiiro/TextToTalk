using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace TextToTalk.Backends
{
    public class StreamSoundQueue(PluginConfiguration config) : SoundQueue<StreamSoundQueueItem>
    {
        private static readonly WaveFormat waveFormat = new(24000, 16, 1);
        private readonly object soundLock = new();
        private readonly HashSet<DirectSoundOut> activeOutputs = new();

        protected override void OnSoundLoop(StreamSoundQueueItem nextItem)
        {
            PlayStream(nextItem.Data, nextItem.Format, nextItem.Volume);
        }

        private void PlayStream(MemoryStream dataStream, StreamFormat format, float volume)
        {
            using var speechCompleted = new ManualResetEventSlim(false);
            DirectSoundOut? soundOut = null;

            try
            {
                using WaveStream reader = format switch
                {
                    StreamFormat.Mp3 => new Mp3FileReader(dataStream),
                    StreamFormat.Wave => new WaveFileReader(dataStream),
                    StreamFormat.Raw => new RawSourceWaveStream(dataStream, waveFormat),
                    _ => throw new NotSupportedException(),
                };

                // Adjust the volume of the audio data. The per-item volume comes from the
                // backend's voice preset (or 1.0 for the System backend, which applies its
                // preset volume natively via SAPI before reaching this point); the global
                // multiplier is applied uniformly here so every backend honors it consistently.
                var sampleProvider = reader.ToSampleProvider();
                var effectiveVolume = volume * config.GlobalVolume;
                var volumeSampleProvider = new VolumeSampleProvider(sampleProvider) { Volume = effectiveVolume };
                var playbackDeviceId = config.SelectedAudioDeviceGuid;

                // Play the sound
                soundOut = new DirectSoundOut(playbackDeviceId);
                soundOut.PlaybackStopped += (_, _) => speechCompleted.Set();
                soundOut.Init(volumeSampleProvider);

                lock (this.soundLock)
                {
                    this.activeOutputs.Add(soundOut);
                }

                soundOut.Play();
                speechCompleted.Wait();
            }
            catch (Exception ex)
            {
                DetailedLog.Error(ex, "Failed to play TTS stream");
            }
            finally
            {
                // Cleanup
                if (soundOut != null)
                {
                    lock (this.soundLock)
                    {
                        this.activeOutputs.Remove(soundOut);
                    }

                    soundOut.Dispose();
                }

                dataStream.Dispose();
            }
        }

        protected override void OnSoundCancelled()
        {
            StopAllWaveOut();
        }

        public void EnqueueSound(MemoryStream data, TextSource source, StreamFormat format, float volume)
        {
            if (source == TextSource.IpcConcurrent)
            {
                // Play immediately
                Task.Run(() => PlayStream(data, format, volume));
                return;
            }

            // Queue for sequential playback
            AddQueueItem(new StreamSoundQueueItem
            {
                Data = data,
                Volume = volume,
                Source = source,
                Format = format,
            });
        }

        private void StopAllWaveOut()
        {
            List<DirectSoundOut> outputsSnapshot;
            lock (this.soundLock)
            {
                outputsSnapshot = this.activeOutputs.ToList();
            }

            foreach (var output in outputsSnapshot)
            {
                try
                {
                    output.Stop();
                }
                catch (ObjectDisposedException)
                {
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopAllWaveOut();
            }

            base.Dispose(disposing);
        }
    }
}
