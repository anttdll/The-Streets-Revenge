using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace DialogueSystem
{
    [System.Serializable]
    public class Line
    {
        public string speakerName;
        [TextArea(2, 5)] public string text;
        public Sprite portrait;
        public string actionAfter; // vazio = nada. Ex: "andar", "girar", "sumir"
    }

    public class DialogueManager : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text dialogueText;
        [SerializeField] private Image portraitImage;
        [SerializeField] private GameObject continueIcon;

        [Header("Text Settings")]
        [SerializeField] private float delay = 0.04f;

        [Header("Sound")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip typingSound;

        [Header("Dialogue")]
        [SerializeField] private bool playOnStart = true;
        [SerializeField] private Line[] lines;

        // Usados pelo CutsceneController
        public event System.Action<Line> OnLineShown;
        public System.Func<string, IEnumerator> ActionHandler;

        private CanvasGroup group;
        private int index;
        private bool typing;
        private bool busy;
        private bool dialogueActive;
        private Coroutine routine;
        private Line[] currentLines;
        public event System.Action OnDialogueEnded;

        private void Awake()
        {
            group = panel.GetComponent<CanvasGroup>();
            if (group == null) group = panel.AddComponent<CanvasGroup>();
        }

        private void Start()
        {
            if (playOnStart) StartDialogue(lines);
            else SetVisible(false);
        }

        // Esconde/mostra a caixa SEM desativar o objeto
        private void SetVisible(bool visible)
        {
            group.alpha = visible ? 1f : 0f;
            group.blocksRaycasts = visible;
            group.interactable = visible;
        }

        public void StartDialogue(Line[] newLines)
        {
            currentLines = newLines;
            index = 0;
            dialogueActive = true;
            SetVisible(true);
            ShowLine();
        }

        public IEnumerator PlayAndWait(Line[] newLines)
        {
            StartDialogue(newLines);
            while (dialogueActive || busy) yield return null;
        }

        private void Update()
        {
            if (!dialogueActive || busy) return;

            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))
            {
                if (typing)
                {
                    // 1º clique: mostra o texto inteiro
                    if (routine != null) StopCoroutine(routine);
                    dialogueText.maxVisibleCharacters = int.MaxValue;
                    typing = false;
                    if (continueIcon) continueIcon.SetActive(true);
                }
                else
                {
                    // 2º clique: executa a ação (se tiver) e vai pra próxima fala
                    StartCoroutine(Advance());
                }
            }
        }

        private IEnumerator Advance()
        {
            string action = currentLines[index].actionAfter;

            if (!string.IsNullOrEmpty(action) && ActionHandler != null)
            {
                busy = true;
                SetVisible(false); // esconde a caixa durante a ação
                try
                {
                    yield return ActionHandler(action.Trim().ToLower());
                }
                finally
                {
                    SetVisible(true);
                    busy = false;
                }
            }

            index++;
            if (index < currentLines.Length) ShowLine();
            else EndDialogue();
        }

        private void ShowLine()
        {
            Line line = currentLines[index];

            OnLineShown?.Invoke(line);

            nameText.text = line.speakerName;
            portraitImage.sprite = line.portrait;
            portraitImage.enabled = line.portrait != null;

            if (continueIcon) continueIcon.SetActive(false);

            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(WriteText(line.text));
        }

        private IEnumerator WriteText(string input)
        {
            typing = true;
            dialogueText.text = input;
            dialogueText.maxVisibleCharacters = 0;
            dialogueText.ForceMeshUpdate();

            int total = dialogueText.textInfo.characterCount;

            for (int i = 0; i < total; i++)
            {
                dialogueText.maxVisibleCharacters = i + 1;

                char c = dialogueText.textInfo.characterInfo[i].character;
                if (audioSource != null && typingSound != null && char.IsLetterOrDigit(c))
                {
                    audioSource.pitch = Random.Range(0.95f, 1.05f);
                    audioSource.PlayOneShot(typingSound);
                }

                yield return new WaitForSeconds(delay);
            }

            typing = false;
            if (continueIcon) continueIcon.SetActive(true);
        }

        private void EndDialogue()
        {
            dialogueActive = false;
            SetVisible(false);
            OnDialogueEnded?.Invoke();
        }
    }
}