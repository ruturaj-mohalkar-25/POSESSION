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
            var metal = Resources.Load<Material>("Gold/Wall");
            var cyan = Resources.Load<Material>("Gold/Teal");
            var amber = Resources.Load<Material>("Gold/DoorBrass");
            PanelPart(frame, "Top metal frame", new Vector3(0f, 1.5f, -.12f), new Vector3(6.35f, .18f, .18f), metal);
            PanelPart(frame, "Bottom metal frame", new Vector3(0f, -1.5f, -.12f), new Vector3(6.35f, .18f, .18f), metal);
            PanelPart(frame, "Left metal frame", new Vector3(-3.1f, 0f, -.12f), new Vector3(.18f, 3.15f, .18f), metal);
            PanelPart(frame, "Right metal frame", new Vector3(3.1f, 0f, -.12f), new Vector3(.18f, 3.15f, .18f), metal);
            PanelPart(frame, "Left cyan edge", new Vector3(-2.88f, 0f, -.2f), new Vector3(.06f, 2.35f, .06f), cyan);
            PanelPart(frame, "Right cyan edge", new Vector3(2.88f, 0f, -.2f), new Vector3(.06f, 2.35f, .06f), cyan);
            PanelPart(frame, "Amber access pad", new Vector3(0f, -1.72f, -.2f), new Vector3(.75f, .25f, .12f), amber);
        }

        private static void PanelPart(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.layer = 2;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            Destroy(part.GetComponent<Collider>());
            if (material != null) part.GetComponent<Renderer>().sharedMaterial = material;
        }

        private IEnumerator RevealCode()
        {
            string[] frames = { "DECRYPTING\n[----]", "DECRYPTING\n[#---]", "DECRYPTING\n[###-]", "DECRYPTING\n[####]" };
            foreach (string frame in frames)
            {
                if (terminalText != null) terminalText.text = frame;
                yield return new WaitForSeconds(.18f);
            }
            IsCodeRevealed = true;
            if (terminalText != null)
                terminalText.text = "VAULT CODE\n<size=110>" + CodeText + "</size>\n<size=42>MEMORIZE THIS CODE</size>";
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
