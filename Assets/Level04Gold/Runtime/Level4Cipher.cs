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
            foreach (var child in GetComponentsInChildren<Transform>(true))
                if (child.name == "Clockwise triangle" || child.name == "Counterclockwise square")
                    child.gameObject.SetActive(false);

            foreach (var text in GetComponentsInChildren<TextMesh>(true))
            {
                if (!text.text.Contains("CW") && !text.name.Contains("CW")
                    && !text.text.Contains("4-DIGIT") && !text.name.Contains("4-DIGIT")) continue;
                text.gameObject.SetActive(false);
            }

            if (recoveryPoint == null || transform.Find("Upper floor cipher terminal") != null) return;

            var display = new GameObject("Upper floor cipher terminal", typeof(TextMesh));
            display.layer = 2;
            display.transform.SetParent(transform, true);
            terminalText = display.GetComponent<TextMesh>();
            terminalText.text = "CIPHER TERMINAL\n[F] ACCESS";
            terminalText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            terminalText.fontSize = 64;
            terminalText.characterSize = .09f;
            terminalText.anchor = TextAnchor.MiddleCenter;
            terminalText.alignment = TextAlignment.Center;
            terminalText.fontStyle = FontStyle.Bold;
            terminalText.color = new Color(.25f, 1f, 1f);
            var textRenderer = terminalText.GetComponent<MeshRenderer>();
            textRenderer.sharedMaterial = terminalText.font.material;
            textRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            textRenderer.receiveShadows = false;

            var backing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backing.name = "Code display backing";
            backing.layer = 2;
            backing.transform.SetParent(display.transform, false);
            Destroy(backing.GetComponent<Collider>());
            var backingRenderer = backing.GetComponent<Renderer>();
            var panelMaterial = Resources.Load<Material>("Gold/DoorFrame");
            if (panelMaterial != null) backingRenderer.sharedMaterial = panelMaterial;

            var worldLabel = display.AddComponent<WorldLabel>();
            worldLabel.Init(recoveryPoint, new Vector3(0f, 1.65f, 0f), null, null, "", null,
                false, backingRenderer);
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
            if (terminalText != null) terminalText.text = "VAULT CODE\n" + CodeText + "\nMEMORIZE THIS CODE";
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
