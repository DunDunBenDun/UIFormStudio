#if UNITY_EDITOR
using UIFormStudio.Editor.Cli;
namespace UIFormStudio.Editor
{
    internal static class AiProviderFactory
    {
        internal static CliAiProvider Create(StudioUGUIParser parser)
        {
            return Create(parser != null ? parser.AiProviderConfig.mode : AiMode.Codex);
        }
        internal static CliAiProvider Create(AiMode mode) => new CliAiProvider(AiProfiles.Preset(mode));
        internal static CliAiProvider CreateById(string id)
        {
            switch (id)
            {
                case "Claude": return Create(AiMode.Claude);
                case "Codex": return Create(AiMode.Codex);
                case "OpenCode": return Create(AiMode.OpenCode);
                case "Qoder": return Create(AiMode.Qoder);
                case "Cursor": return Create(AiMode.Cursor);
                default: return null;
            }
        }
    }
}
#endif
