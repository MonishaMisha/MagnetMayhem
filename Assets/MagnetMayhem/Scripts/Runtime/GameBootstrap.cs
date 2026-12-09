using System;
using System.Collections;
using System.Collections.Generic;
using MagnetMayhem.Audio;
using MagnetMayhem.Config;
using MagnetMayhem.Core;
using MagnetMayhem.Finale;
using MagnetMayhem.Fx;
using MagnetMayhem.Gameplay;
using MagnetMayhem.Input;
using MagnetMayhem.Platform;
using MagnetMayhem.States;
using MagnetMayhem.UI;
using MagnetMayhem.World;
using UnityEngine;

namespace MagnetMayhem
{
    // Builds everything from the PrefabCatalog and wires it up by hand. Views are ticked from
    // here instead of their own Update so the frame order stays fixed.
    public sealed class GameBootstrap : MonoBehaviour, ICoroutineRunner
    {
        [SerializeField] private PrefabCatalog _prefabs;
        [SerializeField] private GameConfig _config = new GameConfig();
        [Tooltip("Run the demo bot when entering play mode in the editor (same as ?autoplay=1 on the web).")]
        [SerializeField] private bool _editorAutoplay;

        private readonly List<ITickable> _lateTickables = new List<ITickable>();
        private readonly List<IDisposable> _disposables = new List<IDisposable>();
        private InputRouter _input;
        private StateMachine _machine;
        private IVisibilitySource _visibility;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            var missing = "the PrefabCatalog itself";
            if (_prefabs == null || !_prefabs.Validate(out missing))
            {
                Debug.LogError("[MagnetMayhem] GameBootstrap needs a complete PrefabCatalog. Missing: " + missing,
                    this);
                enabled = false;
                return;
            }

            Compose();
        }

        private void Compose()
        {
            var config = _config;
            var layout = new WorldLayout();
            IEventBus events = new EventBus();

            // Platform
            AdPlatformFactory.Create(config.Store, out var store, out _visibility, out var lifecycle);
            _disposables.Add(new PauseController(_visibility));
            var options = LaunchOptions.FromEnvironment(_editorAutoplay);

            // Cameras
            var cameraRig = Spawn(_prefabs.Camera);
            cameraRig.Init(layout);
            var ui = Spawn(_prefabs.Ui);

            // World
            Spawn(_prefabs.Scenery);
            var belt = Spawn(_prefabs.Belt);
            belt.Init(layout, config.Gameplay.BeltSpeed);
            var crusher = Spawn(_prefabs.Crusher);
            crusher.Init(layout);
            var crane = Spawn(_prefabs.Crane);
            crane.Init(layout, config.Gameplay.MagnetRange);

            // Gameplay
            var items = new ItemWorld();
            var catalog = new ItemCatalog(_prefabs.Items, config.Spawn, config.Gameplay);
            var clump = new Clump(crane);
            var progress = new ProgressTracker(config.Gameplay.PartsToBuildRobot, events);
            var timer = new AttemptTimer(config.Gameplay.AttemptDuration);
            var attractor = new MagnetAttractor(crane, clump, items, items, catalog, events, config.Gameplay);
            var gravity = config.Gameplay.Gravity;
            var motion = new ItemMotionSystem(items);
            motion.Register(ItemState.OnBelt, new BeltMotion(layout, belt));
            motion.Register(ItemState.Pulled, attractor);
            motion.Register(ItemState.Falling, new FallingMotion(layout, crusher, items, gravity));
            motion.Register(ItemState.Flung, new FlungMotion(layout, items, gravity));
            motion.Register(ItemState.Sinking, new SinkingMotion(items, gravity));
            motion.Register(ItemState.Banked, new BankedMotion(crusher, items, progress, gravity));
            var controller = new MagnetController(crane, clump, crusher, cameraRig, events, config.Gameplay);
            var spawner = new Spawner(catalog, items, layout, config.Spawn);
            var session = new GameSession(layout, items, spawner, motion, attractor, controller, clump, crane, belt,
                crusher, progress, timer);

            // Input
            IPointerInput pointer = new LegacyPointerInput();
            if (options.Autoplay)
                pointer = new TakeoverPointerInput(pointer,
                    new AutoplayPointerInput(session, cameraRig.Camera, layout.MagnetY));
            _input = new InputRouter(pointer, ui.ScreenToUi);

            // UI
            var install = ui.Install;
            var hud = ui.Hud;
            var tutorial = ui.Tutorial;
            var fail = ui.Fail;
            var endCard = ui.EndCard;
            var worldCamera = cameraRig.Camera;
            IGameFlow flow = null;
            install.Init(ui, events, store.OpenStore);
            hud.Init(ui, session, events);
            tutorial.Init(ui,
                () => ui.FromWorld(worldCamera, new Vector3(-1.2f, layout.BeltTopY + 0.2f, 0f)),
                () => ui.FromWorld(worldCamera, crusher.Mouth + Vector3.up * 0.4f));
            fail.Init(ui, events, () => flow.Retry());
            endCard.Init(ui, events, store.OpenStore);
            _input.Register(install.Button);
            _input.Register(fail.RetryButton);
            _input.Register(endCard.PlayButton);

            // FX
            var particles = new ParticleFx(_prefabs.Particle);
            var floatingText = new FloatingTextFx(_prefabs.FloatingText);
            var shake = new CameraShake(cameraRig);
            _disposables.Add(new FxDirector(events, particles, floatingText, shake, crusher,
                config.Gameplay.HazardKnockFraction));
            _disposables.Add(new AudioDirector(events, new SfxPlayer(gameObject)));

            // Finale
            var robot = Spawn(_prefabs.Robot);
            robot.Init(new Vector3(0f, layout.FloorY, 0f));
            var monster = Spawn(_prefabs.Monster);
            monster.Init();
            var finale = new FinaleDirector(this, events, layout, robot, monster, crusher,
                new[] { belt.Root, crusher.Root }, new[] { crane.Root });

            // Flow
            var context = new GameContext
            {
                Session = session,
                Input = _input,
                Events = events,
                Options = options,
                Lifecycle = lifecycle,
                Finale = finale,
                Hud = hud,
                Tutorial = tutorial,
                FailView = fail,
                EndCard = endCard
            };
            _machine = new StateMachine();
            var gameFlow = new GameFlow(_machine, context, config.Gameplay.Retries);
            flow = gameFlow;

            _lateTickables.Add(particles);
            _lateTickables.Add(floatingText);
            _lateTickables.Add(shake);
            _lateTickables.Add(cameraRig);
            _lateTickables.Add(ui);
            _lateTickables.Add(hud);
            _lateTickables.Add(tutorial);
            _lateTickables.Add(fail);
            _lateTickables.Add(endCard);
            _lateTickables.Add(install);

            hud.Hide();
            tutorial.Hide();
            install.Show();
            gameFlow.Begin();
            lifecycle.GameReady();
        }

        private void Update()
        {
            var deltaTime = Mathf.Min(Time.deltaTime, 1f / 20f);
#if UNITY_EDITOR
            if (UnityEngine.Input.GetKeyDown(KeyCode.V) && _visibility is EditorAdPlatform editor)
                editor.SimulateVisibility(Time.timeScale == 0f);
#endif
            _input.Tick(deltaTime);
            _machine.Tick(deltaTime);
            foreach (var tickable in _lateTickables) tickable.Tick(deltaTime);
        }

        private void OnDestroy()
        {
            foreach (var disposable in _disposables) disposable.Dispose();
            _disposables.Clear();
        }

        private static T Spawn<T>(T prefab) where T : UnityEngine.Object
        {
            var instance = Instantiate(prefab);
            instance.name = prefab.name;
            return instance;
        }

        public Coroutine Run(IEnumerator routine) => StartCoroutine(routine);
        public void Stop(Coroutine routine) => StopCoroutine(routine);
    }
}
