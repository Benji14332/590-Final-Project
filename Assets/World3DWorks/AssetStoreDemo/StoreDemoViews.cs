using UnityEngine;

namespace World3DWorks.AssetStore
{
    public sealed class StoreDemoViews : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera = null;
        [SerializeField] private Component[] models = System.Array.Empty<Component>();
        [SerializeField] private bool fitOverview;

        private Vector3 overview;
        private Quaternion heading;
        private float overviewSize;
        private int selected = -1;
        private bool rear;
        private bool street;
        private bool walking;
        private bool navigationVisible = true;
        private bool overviewOrthographic;
        private float overviewFieldOfView;
        private float walkPosition;
        private Vector3 nearEnd;
        private Vector3 farEnd;

        private const float EyeHeight = 1.8f;
        private const float WalkingSpeed = 5f / 3.6f;
        private const int PanelWidth = 228;
        private const int PanelMargin = 12;
        private const int PanelHeight = 424;

        private Rect NavigationArea => new Rect(
            Mathf.Max(PanelMargin, Screen.width - PanelWidth - PanelMargin),
            PanelMargin, PanelWidth, navigationVisible ? PanelHeight : 26);

        public bool PointerOverNavigation()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null)
                return false;
            var position = mouse.position.ReadValue();
#else
            Vector2 position = Input.mousePosition;
#endif
            position.y = Screen.height - position.y;
            return NavigationArea.Contains(position);
        }

        public void StopStreetWalk() => walking = false;

        public void RestoreOverview()
        {
            SendMessage("ReleaseDemoCamera", SendMessageOptions.DontRequireReceiver);
            selected = -1;
            street = walking = false;
            viewCamera.orthographic = overviewOrthographic;
            viewCamera.fieldOfView = overviewFieldOfView;
            viewCamera.orthographicSize = overviewSize;
            viewCamera.transform.SetPositionAndRotation(overview, heading);
        }

        private void Awake()
        {
            if (viewCamera == null)
                return;

            if (fitOverview)
                FrameBuildings();
            overview = viewCamera.transform.position;
            heading = viewCamera.transform.rotation;
            overviewSize = viewCamera.orthographicSize;
            overviewOrthographic = viewCamera.orthographic;
            overviewFieldOfView = viewCamera.fieldOfView;
        }

        private void FrameBuildings()
        {
            var combined = new Bounds();
            var found = false;
            foreach (var model in models)
            {
                var visible = VisibleBounds(model);
                if (!visible.HasValue)
                    continue;
                if (!found)
                    combined = visible.Value;
                else
                    combined.Encapsulate(visible.Value);
                found = true;
            }
            if (!found)
                return;

            var forward = viewCamera.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < .001f)
                return;
            var rotation = Quaternion.LookRotation(forward.normalized + Vector3.down * .15f);
            var right = rotation * Vector3.right;
            var up = rotation * Vector3.up;
            var extents = combined.extents;
            var halfWidth = Vector3.Dot(extents, new Vector3(Mathf.Abs(right.x), Mathf.Abs(right.y), Mathf.Abs(right.z)));
            var halfHeight = Vector3.Dot(extents, new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z)));
            var distance = Mathf.Max(15f, extents.magnitude * 1.5f);
            viewCamera.orthographic = true;
            viewCamera.orthographicSize = Mathf.Max(halfHeight, halfWidth / viewCamera.aspect) * 1.12f;
            viewCamera.transform.SetPositionAndRotation(combined.center - (rotation * Vector3.forward) * distance, rotation);
        }

        private void Update()
        {
            if (!street || !walking)
                return;

            var distance = Vector3.Distance(nearEnd, farEnd);
            walkPosition = Mathf.Clamp01(walkPosition + Time.deltaTime * WalkingSpeed / distance);
            walking = walkPosition < 1f;
            PositionStreetCamera();
        }

        private void OnGUI()
        {
            if (viewCamera == null || models.Length == 0)
                return;

            if (!navigationVisible)
            {
                if (GUI.Button(NavigationArea, "Show camera navigation"))
                    navigationVisible = true;
                return;
            }

            GUILayout.BeginArea(NavigationArea, GUI.skin.box);
            GUILayout.Label("World3DWorks | Camera navigation");
            if (GUILayout.Button("Hide camera navigation"))
                navigationVisible = false;
            if (GUILayout.Button("Overview — all buildings"))
                RestoreOverview();
            for (var i = 0; i < models.Length; i++)
            {
                if (models[i] != null && GUILayout.Button(models[i].gameObject.name))
                {
                    selected = i;
                    Focus();
                }
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Front"))
            {
                rear = false;
                Focus();
            }
            if (GUILayout.Button("Rear"))
            {
                rear = true;
                Focus();
            }
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Street view — all buildings"))
                OpenStreet();

            if (street)
            {
                GUILayout.Label("Street position");
                var position = GUILayout.HorizontalSlider(walkPosition, 0f, 1f);
                if (!Mathf.Approximately(position, walkPosition))
                {
                    walking = false;
                    walkPosition = position;
                    PositionStreetCamera();
                }
                if (GUILayout.Button(walking ? "Pause walk" : "Walk — eye level 1.8 m"))
                {
                    if (walkPosition >= 1f)
                        walkPosition = 0f;
                    walking = !walking;
                    PositionStreetCamera();
                }
            }
            GUILayout.EndArea();
        }

        private void Focus()
        {
            if (selected < 0)
                return;

            var visible = VisibleBounds(models[selected]);
            if (!visible.HasValue)
                return;

            SendMessage("ReleaseDemoCamera", SendMessageOptions.DontRequireReceiver);
            street = walking = false;
            viewCamera.orthographic = overviewOrthographic;
            viewCamera.fieldOfView = overviewFieldOfView;
            var area = visible.Value;
            var forward = heading * Vector3.forward;
            forward.y = 0;
            var facing = Quaternion.AngleAxis(rear ? 163 : -17, Vector3.up) * -forward.normalized;
            var direction = (facing + Vector3.up * .32f).normalized;
            var size = Mathf.Max(area.size.magnitude, 1);
            var distance = size * 1.4f / Mathf.Tan(viewCamera.fieldOfView * .5f * Mathf.Deg2Rad);
            viewCamera.transform.position = area.center + direction * distance;
            viewCamera.transform.LookAt(area.center);
            viewCamera.orthographicSize = size * .7f;
        }

        private void OpenStreet()
        {
            var outwards = heading * Vector3.back;
            outwards.y = 0f;
            if (outwards.sqrMagnitude < .001f)
                return;
            outwards.Normalize();

            var pavement = 0f;
            var frontEdge = float.NegativeInfinity;
            var first = float.PositiveInfinity;
            var last = float.NegativeInfinity;
            var direction = Vector3.Cross(Vector3.up, outwards);
            var found = false;
            foreach (var model in models)
            {
                var visible = VisibleBounds(model);
                if (!visible.HasValue)
                    continue;
                var area = visible.Value;
                var sidewaysExtent = Mathf.Abs(direction.x) * area.extents.x +
                    Mathf.Abs(direction.z) * area.extents.z;
                var frontExtent = Mathf.Abs(outwards.x) * area.extents.x +
                    Mathf.Abs(outwards.z) * area.extents.z;
                var sideways = Vector3.Dot(area.center, direction);
                first = Mathf.Min(first, sideways - sidewaysExtent);
                last = Mathf.Max(last, sideways + sidewaysExtent);
                frontEdge = Mathf.Max(frontEdge, Vector3.Dot(area.center, outwards) + frontExtent);
                pavement = found ? Mathf.Min(pavement, area.min.y) : area.min.y;
                found = true;
            }
            if (!found)
                return;

            SendMessage("ReleaseDemoCamera", SendMessageOptions.DontRequireReceiver);
            var walkLine = (frontEdge + 9f) * outwards + (pavement + EyeHeight) * Vector3.up;
            nearEnd = walkLine + direction * (first - 3f);
            farEnd = walkLine + direction * (last + 3f);
            selected = -1;
            street = true;
            walking = false;
            walkPosition = 0f;
            viewCamera.orthographic = false;
            viewCamera.fieldOfView = 58f;
            PositionStreetCamera();
        }

        private void PositionStreetCamera()
        {
            var path = farEnd - nearEnd;
            var forward = Vector3.Cross(Vector3.up, path).normalized;
            var position = Vector3.Lerp(nearEnd, farEnd, walkPosition);
            var view = forward + .42f * path.normalized + .18f * Vector3.up;
            viewCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(view));
        }

        private static Bounds? VisibleBounds(Component model)
        {
            if (model == null)
                return null;

            Bounds? visible = null;
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                if (!renderer.enabled)
                    continue;
                var combined = visible ?? renderer.bounds;
                combined.Encapsulate(renderer.bounds);
                visible = combined;
            }
            return visible;
        }
    }
}
