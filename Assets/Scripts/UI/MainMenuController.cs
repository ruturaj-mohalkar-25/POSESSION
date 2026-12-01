using UnityEngine;
using UnityEngine.UI;

namespace Possession
{
    public class MainMenuController : MonoBehaviour
    {
        [Header("Main")]
        [SerializeField] private GameObject mainButtons; // PLAY + QUIT
        [SerializeField] private GameObject quitButton;

        [Header("Level Select")]
        [SerializeField] private GameObject levelSelectPanel;
        [SerializeField] private Button[] levelButtons;
        private readonly string[] levelScenes = CampaignLevels.PlayableSceneNames;
        // Level 0 is the tutorial; it sits before Level 1 on the level select and is always playable.
        public const int Level0Index = -1;
        public int SelectedLevelIndex { get; private set; }
        public GameDifficulty SelectedDifficulty => CampaignDifficulty.Current;
        private ReferenceMenuView presentation;
        private bool loading;

        private void Start()
        {
            // Arriving from a paused Game Over / Level Complete screen
            Time.timeScale = 1f;

            // Browsers can't close the tab, so Quit would do nothing
            if (quitButton != null && Application.platform == RuntimePlatform.WebGLPlayer)
                quitButton.SetActive(false);

            ShowLevelSelect(false);
            // Until Level 0 is finished every campaign level is locked, so start on Level 0
            if (!CampaignProgress.Level0Done && IsAvailable(Level0Index)) SelectedLevelIndex = Level0Index;
            RefreshLevelButtons();
            presentation = gameObject.AddComponent<ReferenceMenuView>();
            presentation.Build(this, mainButtons, levelSelectPanel, levelButtons);
        }

        public void OnPlayButton()
        {
            ShowLevelSelect(true);
            presentation?.Refresh();
        }

        public void OnBackButton()
        {
            ShowLevelSelect(false);
        }

        public void OnLevelButton(int index)
        {
            if (!IsAvailable(index)) return;
            SelectedLevelIndex = index;
            presentation?.Refresh();
        }

        public void OnDifficultyButton(GameDifficulty difficulty)
        {
            CampaignDifficulty.Select(difficulty);
            presentation?.Refresh();
        }

        public bool CanPlayLevel(int index) => IsAvailable(index);
        public void OnPlaySelectedLevel()
        {
            if (loading || !IsAvailable(SelectedLevelIndex)) return;
            loading = true;
            LevelFlow.Load(SelectedLevelIndex == Level0Index ? TutorialScene.Name : levelScenes[SelectedLevelIndex]);
        }

        public void OnQuitButton()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void ShowLevelSelect(bool show)
        {
            if (levelSelectPanel != null) levelSelectPanel.SetActive(show);
            if (mainButtons != null) mainButtons.SetActive(!show);
        }

        private bool IsAvailable(int i) => i == Level0Index ? LevelFlow.IsInBuild(TutorialScene.Name)
            : i >= 0 && i < levelScenes.Length && CampaignProgress.IsUnlocked(i) && LevelFlow.IsInBuild(levelScenes[i]);

        // Levels not yet reached (or not built) stay visible but locked
        private void RefreshLevelButtons()
        {
            if (levelButtons == null) return;
            for (int i = 0; i < levelButtons.Length; i++)
            {
                if (levelButtons[i] == null) continue;
                bool available = IsAvailable(i);
                levelButtons[i].interactable = available;

                var label = levelButtons[i].GetComponentInChildren<Text>();
                if (label != null) label.text = available ? $"LEVEL {i + 1}" : $"LEVEL {i + 1}  (LOCKED)";
            }
        }
    }
}
