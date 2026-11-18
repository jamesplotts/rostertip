using Railroader.Modding;
using UnityEngine;

namespace RosterTip
{
    // Entry point for Railroader's built-in mod loader (0.6+). This class must not
    // touch Harmony types: they only resolve after HarmonyResolver is installed.
    public sealed class ModEntry : IModEntryPoint, IWorldLifecycle
    {
        internal static IModLogger Log;

        private static GameObject _sampler;

        public void OnModLoad(IModContext context)
        {
            Log = context.Log;
            HarmonyResolver.Install(context.ModDirectory);
            Patcher.Patch(context.ModIdentifier);
        }

        public void OnModUnload()
        {
            RosterTooltip.Shutdown();
            RosterHover.RemoveAll();
            ConsistStrip.ReleaseSprite();
            OnWorldUnload();
            Patcher.Unpatch();
            Log = null;
        }

        public void OnWorldLoad()
        {
            if (_sampler == null)
                _sampler = new GameObject("RosterTip ETA", typeof(EtaSampler));
        }

        public void OnWorldUnload()
        {
            RosterTooltip.Shutdown();
            if (_sampler != null)
                Object.Destroy(_sampler);
            _sampler = null;
        }
    }
}
