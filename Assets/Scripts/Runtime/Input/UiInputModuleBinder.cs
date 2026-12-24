using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace HamsterEscape
{
    /// <summary>
    /// Re-points InputSystemUIInputModule at the project-owned UI action map at runtime.
    /// The module first gets Unity's default actions in OnEnable; Start() swaps the asset.
    /// The module remaps its action references by map name + action name, so our UI map uses
    /// the same action names as DefaultInputActions.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class UiInputModuleBinder : MonoBehaviour
    {
        [SerializeField] private InputSystemUIInputModule module;
        [SerializeField] private InputActionAsset actionsAsset;

        public bool IsBound { get; private set; }

        private void Start()
        {
            Bind();
        }

        public void Bind()
        {
            if (module == null) module = GetComponent<InputSystemUIInputModule>();
            if (module == null) return;
            if (actionsAsset == null) actionsAsset = Resources.Load<InputActionAsset>("HamsterEscape");
            if (actionsAsset == null) return;

            var uiMap = actionsAsset.FindActionMap("UI", true);
            if (uiMap == null) return;

            if (module.actionsAsset != actionsAsset)
                module.actionsAsset = actionsAsset;

            // Normally the actionsAsset setter already remapped every reference by name.
            // Assign any that are still missing (for example if the asset was pre-assigned in a serialized scene).
            if (module.point == null || module.point.action == null) module.point = InputActionReference.Create(uiMap.FindAction("Point", true));
            if (module.leftClick == null || module.leftClick.action == null) module.leftClick = InputActionReference.Create(uiMap.FindAction("Click", true));
            if (module.rightClick == null || module.rightClick.action == null) module.rightClick = InputActionReference.Create(uiMap.FindAction("RightClick", true));
            if (module.middleClick == null || module.middleClick.action == null) module.middleClick = InputActionReference.Create(uiMap.FindAction("MiddleClick", true));
            if (module.scrollWheel == null || module.scrollWheel.action == null) module.scrollWheel = InputActionReference.Create(uiMap.FindAction("ScrollWheel", true));
            if (module.move == null || module.move.action == null) module.move = InputActionReference.Create(uiMap.FindAction("Navigate", true));
            if (module.submit == null || module.submit.action == null) module.submit = InputActionReference.Create(uiMap.FindAction("Submit", true));
            if (module.cancel == null || module.cancel.action == null) module.cancel = InputActionReference.Create(uiMap.FindAction("Cancel", true));
            if (module.trackedDevicePosition == null || module.trackedDevicePosition.action == null) module.trackedDevicePosition = InputActionReference.Create(uiMap.FindAction("TrackedDevicePosition", true));
            if (module.trackedDeviceOrientation == null || module.trackedDeviceOrientation.action == null) module.trackedDeviceOrientation = InputActionReference.Create(uiMap.FindAction("TrackedDeviceOrientation", true));

            // The actionsAsset setter remaps references but does not enable the new actions
            // (OnEnable only enabled the default ones), so enable our UI map explicitly.
            if (!uiMap.enabled)
                uiMap.Enable();

            IsBound = module.actionsAsset == actionsAsset;
        }

        /// <summary>Editor/builder configuration.</summary>
        public void Configure(InputSystemUIInputModule inputModule, InputActionAsset asset)
        {
            module = inputModule;
            actionsAsset = asset;
        }
    }
}
