using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using Recharge.Core.Json;
using Recharge.Link;
using Recharge.Link.Game;
using Recharge.Loader.Core;
using Recharge.Loader.Core.Skins;
using Recharge.ModApi;
using UnityEngine;

namespace Recharge.Skinmod
{
    /// <summary>
    /// Skinmod: custom player sprites, dash / double-jump indicators, sounds (chosen in the Recharge app or from the in-game "Skinmod"
    /// row, applied live), as a Recharge mod with id <c>recharge.customskins</c>, bundled with Recharge. It was built into RechargeLoader
    /// until loader 1.1.0 and keeps the same data folder, so installed skins and the chosen skin carry over. Over the app link
    /// (the loader's, Recharge.Link.Game.GameLink) it answers the <c>skin.apply</c> intent and reports state <c>skin</c>.
    /// </summary>
    public sealed class SkinmodMod : IRechargeMod
    {
        public const string ModId = SkinPaths.DataModId;

        /// <summary>How long a skin.apply intent waits for the main thread before it is answered with an error.</summary>
        private static readonly TimeSpan ApplyTimeout = TimeSpan.FromSeconds(10);

        private readonly ConcurrentQueue<(string folder, TaskCompletionSource<bool> done)> _applyQueue =
            new ConcurrentQueue<(string, TaskCompletionSource<bool>)>();

        private SkinController _controller;
        private SkinPanelController _panel;
        private IRechargeHost _host;
        private LinkClient _link;
        private bool _ownsLink;

        public string Id => ModId;
        public string Name => "Skinmod";
        public string DisplayName => "Skinmod";
        public Version Version => new Version(2, 2, 0);

        public void OnLoad(IRechargeHost host)
        {
            _host = host;
            var go = new GameObject("SkinController");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _controller = go.AddComponent<SkinController>();
            _controller.Init(host);

            var panelGo = new GameObject("SkinPanelController");
            UnityEngine.Object.DontDestroyOnLoad(panelGo);
            _panel = panelGo.AddComponent<SkinPanelController>();
            _panel.Init(host, _controller);
            PauseMenuHelper.OnMenuReady(host, menu => _panel.InstallMenuRow(menu));

            // Let the multiplayer module show each player's skin on their ghost.
            SkinGhostBridge.Current = new GhostBridge(_controller);

            ConnectLink(host);
        }

        // Exposes the local skin and per-folder sprite resolution to the Net
        // module through Recharge.ModApi, with no cross-module reference.
        private sealed class GhostBridge : ISkinGhostBridge
        {
            private readonly SkinController _controller;
            public GhostBridge(SkinController controller) => _controller = controller;
            public string LocalSkinFolder => _controller != null ? _controller.CurrentFolder : null;
            public bool HasSkin(string folder) => _controller != null && _controller.HasSkin(folder);
            public Sprite ResolveSprite(string folder, Sprite vanillaSprite)
                => _controller != null ? _controller.ResolveFor(folder, vanillaSprite) : null;
        }

        private void ConnectLink(IRechargeHost host)
        {
            try
            {
                _link = GameLink.Client;
                if (_link == null)
                {
                    _link = LinkClient.FromEnvironment();
                    _ownsLink = _link != null;
                }
                if (_link == null) return; // not launched by the app

                _link.OnIntent(SkinLinkProtocol.ApplyIntent, OnApplyIntent);
                _controller.StateChanged += PublishState;
                host.OnUpdate += DrainApplyQueue;
                PublishState(_controller.CurrentFolder, _controller.CurrentDisplayName);
                if (_ownsLink) _ = _link.ConnectAsync();
            }
            catch (Exception e)
            {
                host.LogWarning("[CustomSkins] couldn't join the app link: " + e.Message);
            }
        }

        private void PublishState(string folder, string name)
        {
            var link = _link;
            if (link == null) return;
            try { _ = link.SetStateAsync(SkinLinkProtocol.StateKey, SkinLinkProtocol.State(folder, name)); }
            catch (Exception e) { _host.LogWarning("[CustomSkins] couldn't report the skin: " + e.Message); }
        }

        // Runs on the link's thread: queue the switch for the main thread and wait for it.
        private async Task OnApplyIntent(JsonNode args)
        {
            string folder = SkinLinkProtocol.ParseApplyArgs(args);
            var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _applyQueue.Enqueue((folder, done));
            var first = await Task.WhenAny(done.Task, Task.Delay(ApplyTimeout)).ConfigureAwait(false);
            if (first != done.Task) throw new TimeoutException("the game did not switch the skin in time");
            if (!await done.Task.ConfigureAwait(false)) throw new InvalidOperationException("no such skin: " + folder);
        }

        private void DrainApplyQueue()
        {
            while (_applyQueue.TryDequeue(out var request))
            {
                try { request.done.TrySetResult(_controller.ApplyFolder(request.folder)); }
                catch (Exception e) { request.done.TrySetException(e); }
            }
        }

        public void OnUnload()
        {
            if (SkinGhostBridge.Current is GhostBridge) SkinGhostBridge.Current = null;
            if (_host != null) _host.OnUpdate -= DrainApplyQueue;
            if (_controller != null) _controller.StateChanged -= PublishState;
            if (_ownsLink && _link != null) _link.Dispose();
            _link = null;
        }
    }
}
