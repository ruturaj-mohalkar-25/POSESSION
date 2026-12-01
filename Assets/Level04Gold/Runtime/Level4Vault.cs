using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Possession.Level04Gold
{
    // The route supplies the challenge; the recovered code keeps progress within this attempt.
    public sealed class Level4Vault : MonoBehaviour
    {
        [SerializeField] private Transform operatorPoint;
        [SerializeField] private Transform doorLeaf, wheelPointer, firstBolt, secondBolt;
        [SerializeField] private GameObject completionPanel;
        [SerializeField] private Level4Cipher cipher;
        private PossessionController player;
        private EngineerEnemy engineer;
        private bool engineerWasEnabled;
        private Canvas overlay;
        private Text codeText, feedbackText, hostTime;
        private Image boltOne, boltTwo;
        private Button submitButton, handleButton;
        private string enteredCode = "";
        private static readonly Color ObjectiveGold = new Color(.95f, .75f, .2f);
        private static readonly Color SuccessGreen = new Color(.2f, .85f, .3f);
        private static readonly Color DangerRed = new Color(.9f, .2f, .2f);
        private Quaternion closedDoor;
        public bool IsInteracting { get; private set; }
        public bool CodeAccepted { get; private set; }
        public string EnteredCode => enteredCode;
        public bool IsOpen { get; private set; }
        public Transform OperatorPoint => operatorPoint;
        public bool HasCipher => cipher != null && cipher.Recovered;

        private void Awake()
        {
            player = FindFirstObjectByType<PossessionController>();
            if (doorLeaf != null) closedDoor = doorLeaf.localRotation;
            if (wheelPointer != null) wheelPointer.gameObject.SetActive(false);
            var oldDial = transform.Find("Vault hinge/Mechanical dial plate");
            if (oldDial != null) oldDial.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            EventBus.LevelCompleted += EndInteraction;
            EventBus.LevelFailed += EndInteraction;
            EventBus.SpiritDied += EndInteraction;
            EventBus.GameComplete += EndInteraction;
            EventBus.Ejected += OnEjected;
        }

        public bool CanOperate()
        {
            if (IsOpen || !HasCipher || operatorPoint == null || Time.timeScale <= 0f || player == null) return false;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != LevelState.InProgress) return false;
            var host = player.PossessedEnemy as EngineerEnemy;
            if (host == null || host.CurrentHP <= 0 || !host.gameObject.activeInHierarchy) return false;
            if (Vector3.Distance(host.transform.position, operatorPoint.position) > 3f
                || Mathf.Abs(host.transform.position.y - operatorPoint.position.y) > 2f) return false;
            foreach (var hit in Physics.RaycastAll(host.transform.position, operatorPoint.position - host.transform.position,
                         Vector3.Distance(host.transform.position, operatorPoint.position), ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(host.transform) || hit.transform.IsChildOf(operatorPoint)) continue;
                return false;
            }
            return true;
        }

        public bool TryBeginInteraction()
        {
            if (IsInteracting || !CanOperate()) return false;
            engineer = (EngineerEnemy)player.PossessedEnemy;
            engineerWasEnabled = engineer.enabled;
            engineer.enabled = false; // Keypad input uses the shared possession timer.
            IsInteracting = true;
            if (overlay == null) BuildOverlay();
            overlay.gameObject.SetActive(true);
            RefreshOverlay();
            return true;
        }

        public void EndInteraction()
        {
            IsInteracting = false;
            if (overlay != null) overlay.gameObject.SetActive(false);
            if (engineer != null) engineer.enabled = engineerWasEnabled;
            engineer = null;
        }

        public void EnterDigit(int digit)
        {
            if (!IsInteracting || !CanOperate() || CodeAccepted || digit < 0 || digit > 9 || enteredCode.Length >= 4) return;
            enteredCode += digit.ToString();
            if (feedbackText != null) feedbackText.text = "";
            RefreshOverlay();
        }

        public void RemoveDigit()
        {
            if (!IsInteracting || CodeAccepted || enteredCode.Length == 0) return;
            enteredCode = enteredCode.Substring(0, enteredCode.Length - 1);
            RefreshOverlay();
        }

        public void ClearCode()
        {
            if (!IsInteracting || CodeAccepted) return;
            enteredCode = "";
            if (feedbackText != null) feedbackText.text = "";
            RefreshOverlay();
        }

        public bool TrySubmitCode()
        {
            if (!IsInteracting || !CanOperate() || CodeAccepted) return false;
            if (enteredCode.Length != 4)
            {
                ShowFeedback("ENTER ALL 4 DIGITS", ObjectiveGold);
                return false;
            }
            if (cipher == null || enteredCode != cipher.CodeText)
            {
                enteredCode = "";
                ShowFeedback("INCORRECT CODE", DangerRed);
                RefreshOverlay();
                return false;
            }
            CodeAccepted = true;
            if (firstBolt != null) firstBolt.localScale = new Vector3(.18f, .28f, .18f);
            if (secondBolt != null) secondBolt.localScale = new Vector3(.18f, .28f, .18f);
            ShowFeedback("CODE ACCEPTED • TURN HANDLE", SuccessGreen);
            RefreshOverlay();
            return true;
        }

        public bool TryOpenHandle()
        {
            if (IsOpen || !IsInteracting || !CodeAccepted || !CanOperate()) return false;
            IsOpen = true;
            EndInteraction();
            var blocker = GetComponent<Collider>();
            if (blocker != null) blocker.enabled = false;
            CanvasGroup end = null;
            if (completionPanel != null)
            {
                end = completionPanel.GetComponent<CanvasGroup>();
                if (end == null) end = completionPanel.AddComponent<CanvasGroup>();
                end.alpha = 0f;
            }
            // Win is accepted now, before expiry can eject the successful operator.
            EventBus.LevelCompleted?.Invoke();
            StartCoroutine(OpenAnimation(end));
            return true;
        }

        private IEnumerator OpenAnimation(CanvasGroup end)
        {
            for (float t = 0f; t < 1.1f; t += Time.unscaledDeltaTime)
            {
                if (doorLeaf != null) doorLeaf.localRotation = closedDoor * Quaternion.Euler(0f, -105f * Mathf.SmoothStep(0, 1, t / .8f), 0f);
                if (end != null) end.alpha = Mathf.Clamp01((t - .65f) / .4f);
                yield return null;
            }
            if (end != null) end.alpha = 1f;
        }

        private void Update()
        {
            if (player == null) player = FindFirstObjectByType<PossessionController>();
            if (Time.timeScale <= 0f) return;
            if (IsInteracting)
            {
                if (!CanOperate() || player.PossessedEnemy != engineer) { EndInteraction(); return; }
                for (int digit = 0; digit <= 9; digit++)
                    if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0 + digit))
                        || Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad0 + digit))) EnterDigit(digit);
                if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Delete)) RemoveDigit();
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                { if (!CodeAccepted) TrySubmitCode(); else TryOpenHandle(); }
                if (Input.GetKeyDown(KeyCode.F)) EndInteraction();
                RefreshHostTime();
            }
            else if (Input.GetKeyDown(KeyCode.F) && CanOperate()) TryBeginInteraction();
        }

        private void LateUpdate()
        {
            // The shared pause menu owns Escape/P and must stay above the vault controls.
            if (overlay != null) overlay.gameObject.SetActive(IsInteracting && Time.timeScale > 0f);
        }

        private void OnEjected(EnemyBase host, bool forced)
        {
            if (IsInteracting && host == engineer) EndInteraction();
        }

        private void OnDisable()
        {
            EventBus.LevelCompleted -= EndInteraction;
            EventBus.LevelFailed -= EndInteraction;
            EventBus.SpiritDied -= EndInteraction;
            EventBus.GameComplete -= EndInteraction;
            EventBus.Ejected -= OnEjected;
            EndInteraction();
        }
        private void OnDestroy() { if (overlay != null) Destroy(overlay.gameObject); }

        private void RefreshOverlay()
        {
            if (codeText != null) codeText.text = CodeAccepted ? "UNLOCKED" : enteredCode.PadRight(4, '–');
            if (boltOne != null) boltOne.color = CodeAccepted ? SuccessGreen : GoldTheme.Secondary;
            if (boltTwo != null) boltTwo.color = CodeAccepted ? SuccessGreen : GoldTheme.Secondary;
            if (submitButton != null) submitButton.interactable = !CodeAccepted && enteredCode.Length == 4;
            if (handleButton != null) handleButton.interactable = CodeAccepted;
            RefreshHostTime();
        }

        private void RefreshHostTime()
        {
            if (hostTime == null || player == null) return;
            hostTime.text = $"HOST {Mathf.Max(0f, player.PossessTimer):0.0}s";
            float fraction = player.PossessDuration > 0f ? player.PossessTimer / player.PossessDuration : 0f;
            hostTime.color = fraction <= .2f ? DangerRed : fraction <= .35f ? ObjectiveGold : GoldTheme.TextColor;
        }

        private void ShowFeedback(string value, Color color)
        {
            if (feedbackText == null) return;
            feedbackText.text = value;
            feedbackText.color = color;
        }

        private void BuildOverlay()
        {
            var root = new GameObject("Vault keypad", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            overlay = root.GetComponent<Canvas>(); overlay.renderMode = RenderMode.ScreenSpaceOverlay; overlay.sortingOrder = 60;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            var panel = ImageNode(root.transform, "Digital lock", new Vector2(0, 30), new Vector2(620, 760), GoldTheme.Panel);
            panel.raycastTarget = true;
            GoldTheme.Box(panel.transform, "Accent", new Vector2(0, .994f), Vector2.one, GoldTheme.Teal);
            var title = Label(panel.transform, "VAULT • ENGINEER", new Vector2(-110, 361), new Vector2(410, 42), 30, GoldTheme.TextColor, "VaultTitle");
            title.alignment = TextAnchor.MiddleLeft;
            hostTime = Label(panel.transform, "", new Vector2(230, 361), new Vector2(170, 38), 24, GoldTheme.TextColor, "HostTime");
            hostTime.alignment = TextAnchor.MiddleRight;

            Label(panel.transform, "ENTER RECOVERED 4-DIGIT CODE", new Vector2(0, 250), new Vector2(520, 36), 21, GoldTheme.Teal);
            var display = ImageNode(panel.transform, "Code display", new Vector2(0, 196), new Vector2(420, 72), GoldTheme.Secondary);
            codeText = Label(display.transform, "––––", Vector2.zero, new Vector2(390, 62), 52, GoldTheme.TextColor, "EnteredCode");
            boltOne = ImageNode(panel.transform, "Bolt one", new Vector2(-238, 196), new Vector2(20, 52), GoldTheme.Secondary);
            boltTwo = ImageNode(panel.transform, "Bolt two", new Vector2(238, 196), new Vector2(20, 52), GoldTheme.Secondary);

            for (int digit = 1; digit <= 9; digit++)
            {
                int captured = digit;
                int row = (digit - 1) / 3;
                int column = (digit - 1) % 3;
                Button(panel.transform, "Digit" + digit, digit.ToString(), new Vector2((column - 1) * 130, 105 - row * 86), new Vector2(106, 66), () => EnterDigit(captured), true);
            }
            Button(panel.transform, "ClearCode", "CLEAR", new Vector2(-130, -153), new Vector2(106, 66), ClearCode);
            Button(panel.transform, "Digit0", "0", new Vector2(0, -153), new Vector2(106, 66), () => EnterDigit(0), true);
            Button(panel.transform, "DeleteDigit", "DEL", new Vector2(130, -153), new Vector2(106, 66), RemoveDigit);
            submitButton = Button(panel.transform, "SubmitCode", "SUBMIT CODE", new Vector2(0, -235), new Vector2(366, 54), () => TrySubmitCode(), true);
            feedbackText = Label(panel.transform, "", new Vector2(0, -282), new Vector2(540, 32), 21, GoldTheme.TextColor, "VaultFeedback");
            handleButton = Button(panel.transform, "TurnHandle", "TURN HANDLE", new Vector2(-120, -335), new Vector2(260, 48), () => TryOpenHandle(), true);
            Button(panel.transform, "LeaveVault", "LEAVE [F]", new Vector2(160, -335), new Vector2(220, 48), EndInteraction);
            Label(panel.transform, "NUMBER KEYS   •   ENTER SUBMIT   •   E EJECT", new Vector2(0, -372), new Vector2(560, 24), 17, GoldTheme.TextColor, "VaultControls");
        }
        private static Image ImageNode(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(Image)); node.transform.SetParent(parent, false);
            var rect = node.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f; rect.anchoredPosition = pos; rect.sizeDelta = size;
            var image = node.GetComponent<Image>(); image.color = color; image.raycastTarget = false; return image;
        }
        private static Text Label(Transform parent, string text, Vector2 pos, Vector2 size, int font, Color color, string name = "Label")
        {
            var label = GoldTheme.Label(parent, name, text, font, Vector2.one * .5f, Vector2.one * .5f);
            var rect = label.rectTransform; rect.pivot = Vector2.one * .5f; rect.anchoredPosition = pos; rect.sizeDelta = size;
            label.color = color;
            return label;
        }
        private static Button Button(Transform parent, string name, string text, Vector2 pos, Vector2 size,
            UnityEngine.Events.UnityAction action, bool primary = false)
        {
            var button = GoldTheme.Button(parent, name, text, Vector2.one * .5f, Vector2.one * .5f, primary);
            var rect = button.GetComponent<RectTransform>(); rect.pivot = Vector2.one * .5f; rect.anchoredPosition = pos; rect.sizeDelta = size;
            GoldTheme.Style(button.GetComponentInChildren<Text>(), 24, TextAnchor.MiddleCenter);
            button.onClick.AddListener(action);
            return button;
        }
    }
}
