using System;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;

namespace TextToTalk.Services;

public sealed class TextToTalkIpc : IDisposable
{
    private readonly ICallGateProvider<string, string, object?> sayProvider;
    private readonly ICallGateProvider<string, string, object?> sayConcurrentProvider;
    private readonly ICallGateProvider<object?> cancelAllSpeechProvider;
    private readonly ICallGateProvider<bool> isEnabledProvider;

    public TextToTalkIpc(
        IDalamudPluginInterface pluginInterface,
        Action<string, string> say,
        Action<string, string> sayConcurrent,
        Action cancelAllSpeech,
        Func<bool> isEnabled)
    {
        this.sayProvider = pluginInterface.GetIpcProvider<string, string, object?>("TextToTalk.Say");
        this.sayProvider.RegisterAction(say);

        this.sayConcurrentProvider = pluginInterface.GetIpcProvider<string, string, object?>("TextToTalk.SayConcurrent");
        this.sayConcurrentProvider.RegisterAction(sayConcurrent);

        this.cancelAllSpeechProvider =
            pluginInterface.GetIpcProvider<object?>("TextToTalk.CancelAllSpeech");
        this.cancelAllSpeechProvider.RegisterAction(cancelAllSpeech);

        this.isEnabledProvider = pluginInterface.GetIpcProvider<bool>("TextToTalk.IsEnabled");
        this.isEnabledProvider.RegisterFunc(isEnabled);
    }

    public void Dispose()
    {
        this.sayProvider.UnregisterAction();
        this.sayConcurrentProvider.UnregisterAction();
        this.cancelAllSpeechProvider.UnregisterAction();
        this.isEnabledProvider.UnregisterFunc();
    }
}
