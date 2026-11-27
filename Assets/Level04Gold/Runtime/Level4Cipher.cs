using System.Collections;
using UnityEngine;

namespace Possession.Level04Gold
{
    public sealed class Level4Cipher : MonoBehaviour
    {
        [SerializeField] private Transform recoveryPoint;
        [SerializeField] private GameObject moduleVisual;
        [SerializeField] private Renderer recoveredLamp;
        [SerializeField] private Level4AccessGate[] returnGates;
        private PossessionController player;
        private TextMesh terminalText;
        private Transform leftShutter, rightShutter, accessLever;
        private static int lastGeneratedCode = -1;

        public bool Recovered { get; private set; }
        public Transform RecoveryPoint => recoveryPoint;
        public int Code { get; private set; }
        public string CodeText => Code.ToString("0000");
        public string Hint => "CODE RECOVERED  •  RETURN TO VAULT";
        public bool IsCodeRevealed { get; private set; }

        private void Awake()
        {
            do Code = Random.Range(1000, 10000);
            while (Code == lastGeneratedCode);
            lastGeneratedCode = Code;
            BuildCipherTerminal();
        }

        private void BuildCipherTerminal()
        {
            TextMesh screen = null;
            foreach (var child in GetComponentsInChildren<Transform>(true))
                if (child.name == "Clockwise triangle" || child.name == "Counterclockwise square")
                    child.gameObject.SetActive(false);

            foreach (var text in GetComponentsInChildren<TextMesh>(true))
            {
                bool oldClue = text.text.Contains("CW") || text.name.Contains("CW")
                    || text.text.Contains("4-DIGIT") || text.name.Contains("4-DIGIT");
                if (oldClue && screen == null) screen = text;
                else if (oldClue || text.name == "VAULT CIPHER") text.gameObject.SetActive(false);
            }

            if (recoveryPoint == null) return;
            if (screen == null)
            {
                var display = new GameObject("Cipher screen text", typeof(TextMesh));
                display.transform.SetParent(transform, false);
                screen = display.GetComponent<TextMesh>();
            }
            terminalText = screen;
            terminalText.gameObject.name = "Cipher screen text";
            terminalText.gameObject.layer = 2;
            terminalText.gameObject.SetActive(true);
            terminalText.transform.SetParent(transform, false);
            terminalText.transform.localPosition = new Vector3(0f, 0f, -.19f);
            terminalText.transform.localRotation = Quaternion.identity;
            terminalText.transform.localScale = Vector3.one * .045f;
            terminalText.text = "CIPHER TERMINAL\n[F] ACCESS";
            terminalText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            terminalText.fontSize = 64;
            terminalText.characterSize = 1f;
            terminalText.anchor = TextAnchor.MiddleCenter;
            terminalText.alignment = TextAlignment.Center;
            terminalText.fontStyle = FontStyle.Bold;
            terminalText.richText = true;
            terminalText.color = new Color(.25f, 1f, 1f);
            var textRenderer = terminalText.GetComponent<MeshRenderer>();
            textRenderer.sharedMaterial = terminalText.font.material;
            textRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            textRenderer.receiveShadows = false;

            if (transform.Find("Digital board frame") == null) BuildWallBoardFrame();
        }

        private void BuildWallBoardFrame()
        {
            var frame = new GameObject("Digital board frame").transform;
            frame.SetParent(transform, false);
            var metal = Resources.Load<Material>("Gold/DoorFrame");
            var cyan = Resources.Load<Material>("Gold/Teal");
            var bronze = Resources.Load<Material>("Gold/DoorBrass");
            PanelPart(frame, "Top archive frame", new Vector3(0f, 1.52f, -.15f), new Vector3(6.55f, .25f, .24f), metal);
            PanelPart(frame, "Bottom archive frame", new Vector3(0f, -1.52f, -.15f), new Vector3(6.55f, .25f, .24f), bronze);
            PanelPart(frame, "Left archive frame", new Vector3(-3.18f, 0f, -.15f), new Vector3(.28f, 3.25f, .24f), bronze);
            PanelPart(frame, "Right archive frame", new Vector3(3.18f, 0f, -.15f), new Vector3(.28f, 3.25f, .24f), bronze);
            PanelPart(frame, "Top cyan status", new Vector3(0f, 1.38f, -.29f), new Vector3(1.4f, .07f, .07f), cyan);
            PanelPart(frame, "Left cyan status", new Vector3(-2.92f, 1.1f, -.29f), new Vector3(.14f, .14f, .08f), cyan);
            PanelPart(frame, "Right cyan status", new Vector3(2.92f, 1.1f, -.29f), new Vector3(.14f, .14f, .08f), cyan);

            leftShutter = PanelPart(frame, "Left archive shutter", new Vector3(-1.48f, 0f, -.28f), new Vector3(2.92f, 2.68f, .12f), bronze);
            rightShutter = PanelPart(frame, "Right archive shutter", new Vector3(1.48f, 0f, -.28f), new Vector3(2.92f, 2.68f, .12f), bronze);
            for (int i = -2; i <= 2; i++)
            {
                PanelPart(leftShutter, "Left shutter rib", new Vector3(0f, i * .19f, -.58f), new Vector3(.92f, .045f, .08f), metal);
                PanelPart(rightShutter, "Right shutter rib", new Vector3(0f, i * .19f, -.58f), new Vector3(.92f, .045f, .08f), metal);
            }

            var leverBase = PanelPart(frame, "Lever base", new Vector3(0f, -1.8f, -.2f), new Vector3(.75f, .42f, .18f), metal);
            accessLever = PanelPart(leverBase, "Amber access lever", new Vector3(.32f, 0f, -.65f), new Vector3(.75f, .12f, .12f), bronze);
            accessLever.localRotation = Quaternion.Euler(0f, 0f, 20f);
        }

        private static Transform PanelPart(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.layer = 2;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            Destroy(part.GetComponent<Collider>());
            if (material != null) part.GetComponent<Renderer>().sharedMaterial = material;
            return part.transform;
        }

        private IEnumerator RevealCode()
        {
            string[] frames = { "DECRYPTING\n[----]", "DECRYPTING\n[#---]", "DECRYPTING\n[###-]", "DECRYPTING\n[####]" };
            Vector3 leftClosed = leftShutter != null ? leftShutter.localPosition : Vector3.zero;
            Vector3 rightClosed = rightShutter != null ? rightShutter.localPosition : Vector3.zero;
            Quaternion leverStart = accessLever != null ? accessLever.localRotation : Quaternion.identity;
            const float duration = .9f;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                float progress = Mathf.Clamp01(elapsed / duration);
                float eased = Mathf.SmoothStep(0f, 1f, progress);
                if (leftShutter != null) leftShutter.localPosition = Vector3.Lerp(leftClosed, new Vector3(-3.45f, 0f, leftClosed.z), eased);
                if (rightShutter != null) rightShutter.localPosition = Vector3.Lerp(rightClosed, new Vector3(3.45f, 0f, rightClosed.z), eased);
                if (accessLever != null) accessLever.localRotation = Quaternion.Slerp(leverStart, Quaternion.Euler(0f, 0f, -38f), eased);
                if (terminalText != null) terminalText.text = frames[Mathf.Min(frames.Length - 1, Mathf.FloorToInt(progress * frames.Length))];
                yield return null;
            }
            if (leftShutter != null) leftShutter.localPosition = new Vector3(-3.45f, 0f, leftClosed.z);
            if (rightShutter != null) rightShutter.localPosition = new Vector3(3.45f, 0f, rightClosed.z);
            IsCodeRevealed = true;
            if (terminalText != null)
                terminalText.text = "<size=42>VAULT CODE</size>\n<size=150>" + CodeText + "</size>\n<size=36>MEMORIZE THIS CODE</size>";
            if (recoveredLamp != null) recoveredLamp.material.color = new Color(.25f, 1f, .6f);
        }

        public bool CanRecover(Transform actor)
        {
            if (Recovered || actor == null || recoveryPoint == null || Time.timeScale <= 0f) return false;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != LevelState.InProgress) return false;
            if (player == null) player = FindFirstObjectByType<PossessionController>();
            var engineer = player != null ? player.PossessedEnemy as EngineerEnemy : null;
            if (engineer == null || actor != engineer.transform || !engineer.isActiveAndEnabled
                || !engineer.IsPossessed || engineer.CurrentHP <= 0) return false;
            Vector3 delta = recoveryPoint.position - actor.position;
            if (delta.sqrMagnitude > 2.8f * 2.8f || Mathf.Abs(delta.y) > 2f) return false;
            foreach (var hit in Physics.RaycastAll(actor.position, delta, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(actor) || hit.transform.IsChildOf(transform)
                    || hit.transform.IsChildOf(recoveryPoint)) continue;
                return false;
            }
            return true;
        }

        public bool TryRecover(Transform actor)
        {
            if (!CanRecover(actor)) return false;
            Recovered = true;
            StartCoroutine(RevealCode());
            if (moduleVisual != null) moduleVisual.SetActive(false);
            if (recoveredLamp != null) recoveredLamp.material.color = new Color(1f, .65f, .15f);
            if (returnGates != null)
                foreach (var gate in returnGates)
                    if (gate != null) gate.ReleaseFromMechanism();
            return true;
        }
    }
}
