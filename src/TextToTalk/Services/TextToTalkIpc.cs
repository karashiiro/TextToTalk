using System;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;

namespace TextToTalk.Services;

public sealed class TextToTalkIpc : IDisposable
{
    private readonly ICallGateProvider<string, string, object?> sayProvider;
    private readonly ICallGateProvider<object?> cancelAllSpeechProvider;
    private readonly ICallGateProvider<bool> isEnabledProvider;

    public TextToTalkIpc(
        IDalamudPluginInterface pluginInterface,
        Action<string, string> say,
        Action cancelAllSpeech,
        Func<bool> isEnabled)
    {
        this.sayProvider = pluginInterface.GetIpcProvider<string, string, object?>("TextToTalk.Say");
        this.sayProvider.RegisterAction(say);

        this.cancelAllSpeechProvider =
            pluginInterface.GetIpcProvider<object?>("TextToTalk.CancelAllSpeech");
        this.cancelAllSpeechProvider.RegisterAction(cancelAllSpeech);

        this.isEnabledProvider = pluginInterface.GetIpcProvider<bool>("TextToTalk.IsEnabled");
        this.isEnabledProvider.RegisterFunc(isEnabled);
    }

    public void Dispose()
    {
        this.sayProvider.UnregisterAction();
        this.cancelAllSpeechProvider.UnregisterAction();
        this.isEnabledProvider.UnregisterFunc();
    }
}
