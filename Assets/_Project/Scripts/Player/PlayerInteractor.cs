using UnityEngine;

namespace StealthGame
{
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Interaction")]
        public float interactRange = 3.5f;
        public float probeRadius = 0.35f;
        public float facingDotMin = 0.25f;
        public LayerMask interactMask = ~0;
        public Camera playerCamera;
        public bool debugDraw = true;

        [Header("Throw")]
        public float throwForce = 12f;

        private IInteractable currentHover;
        private GameObject currentHoverGO;
        private ThrowableObject heldObject;
        private PlayerThrower thrower;

        public IInteractable CurrentInteractable => currentHover;
        public GameObject CurrentInteractableGO => currentHoverGO;
        public ThrowableObject HeldObject => heldObject;

        private void Awake()
        {
            thrower = GetComponent<PlayerThrower>();
            if (thrower == null) thrower = gameObject.AddComponent<PlayerThrower>();
        }

        private void Update()
        {
            if (UI.TerminalUI.IsOpen)
            {
                if (_lastHighlighted != null) { _lastHighlighted.SetHighlight(false); _lastHighlighted = null; }
                currentHover = null;
                currentHoverGO = null;
                return;
            }
            UpdateHover();
            HandleInput();
        }

        private static readonly Collider[] _overlapBuffer = new Collider[32];

        private void UpdateHover()
        {
            currentHover = null;
            currentHoverGO = null;

            if (playerCamera == null) return;

            Vector3 origin = transform.position + Vector3.up * 1.0f;
            Vector3 camForward = playerCamera.transform.forward;
            Vector3 facing = new Vector3(camForward.x, 0f, camForward.z);
            if (facing.sqrMagnitude < 0.0001f) facing = transform.forward;
            facing.Normalize();

            Transform selfTransform = transform;

            int count = Physics.OverlapSphereNonAlloc(
                origin, interactRange, _overlapBuffer, interactMask, QueryTriggerInteraction.Collide);

            IInteractable bestInter = null;
            GameObject bestGO = null;
            ThrowableObject bestThrowable = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var c = _overlapBuffer[i];
                if (c == null) continue;
                if (c.transform.IsChildOf(selfTransform)) continue;

                var inter = c.GetComponentInParent<IInteractable>();
                var thr = c.GetComponentInParent<ThrowableObject>();
                if (inter == null && thr == null) continue;

                Vector3 cp = c.bounds.ClosestPoint(origin);
                Vector3 toC = cp - origin;
                toC.y = 0f;
                float dist = toC.magnitude;
                if (dist > interactRange) continue;

                Vector3 dirFlat = dist < 0.05f ? facing : toC / dist;
                float dot = Vector3.Dot(facing, dirFlat);
                if (dot < facingDotMin) continue;

                float score = dist * (2f - dot);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestInter = (inter != null && inter.CanInteract(gameObject)) ? inter : null;
                    bestGO = (inter as MonoBehaviour)?.gameObject;
                    bestThrowable = thr;
                }
            }

            currentHover = bestInter;
            currentHoverGO = bestGO;

            if (bestThrowable != null && heldObject == null)
            {
                bestThrowable.SetHighlight(true);
                if (_lastHighlighted != null && _lastHighlighted != bestThrowable) _lastHighlighted.SetHighlight(false);
                _lastHighlighted = bestThrowable;
                if (currentHover == null)
                {
                    currentHover = bestThrowable;
                    currentHoverGO = bestThrowable.gameObject;
                }
            }
            else if (_lastHighlighted != null)
            {
                _lastHighlighted.SetHighlight(false);
                _lastHighlighted = null;
            }

            _debugCount = count;
            _debugOrigin = origin;
            _debugFacing = facing;
            _debugNames.Clear();
            for (int i = 0; i < count; i++)
            {
                var c = _overlapBuffer[i];
                if (c == null) continue;
                if (c.transform.IsChildOf(selfTransform)) continue;
                string tag = "";
                if (c.GetComponentInParent<IInteractable>() != null) tag += " [I]";
                if (c.GetComponentInParent<ThrowableObject>() != null) tag += " [T]";
                _debugNames.Add(c.name + tag);
            }

            if (debugDraw)
            {
                Debug.DrawRay(origin, facing * interactRange, currentHover != null ? Color.green : Color.yellow, 0f);
            }
        }

        private int _debugCount;
        private Vector3 _debugOrigin;
        private Vector3 _debugFacing;
        private readonly System.Collections.Generic.List<string> _debugNames = new System.Collections.Generic.List<string>(16);

        private void OnGUI()
        {
            if (!debugDraw) return;
            var rect = new Rect(10f, 120f, 560f, 240f);
            GUI.Box(rect, "");
            GUI.color = Color.white;
            string hoverName = currentHoverGO != null ? currentHoverGO.name : "<none>";
            string names = _debugNames.Count > 0 ? string.Join(", ", _debugNames) : "<none>";
            string msg = $"HOVER: {hoverName}\n" +
                         $"Overlap count: {_debugCount}\n" +
                         $"Range: {interactRange:F1}  Held: {(heldObject != null ? heldObject.name : "<none>")}\n" +
                         $"TerminalOpen: {UI.TerminalUI.IsOpen}  Camera: {(playerCamera != null ? "ok" : "NULL")}\n" +
                         $"Facing: ({_debugFacing.x:F2},{_debugFacing.z:F2})\n" +
                         $"Colliders in range: {names}";
            GUI.Label(new Rect(rect.x + 8f, rect.y + 4f, rect.width - 16f, rect.height - 8f), msg);
        }

        private ThrowableObject _lastHighlighted;

        private void HandleInput()
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                if (currentHover != null)
                {
                    currentHover.Interact(gameObject);
                }
            }

            if (Input.GetMouseButtonDown(0) && heldObject != null && Cursor.lockState == CursorLockMode.Locked)
            {
                ThrowHeldObject();
            }
        }

        public void PickUp(ThrowableObject obj)
        {
            if (obj == null || heldObject != null) return;
            heldObject = obj;
            obj.OnPickedUp(this);
            if (thrower != null) thrower.Hold(obj);
        }

        public void ThrowHeldObject()
        {
            if (heldObject == null || playerCamera == null) return;
            var obj = heldObject;
            heldObject = null;
            if (thrower != null) thrower.Release();
            Vector3 releasePos = transform.position + Vector3.up * 1.2f + playerCamera.transform.forward * 0.8f;
            obj.Throw(releasePos, playerCamera.transform.forward * throwForce);
        }
    }
}
