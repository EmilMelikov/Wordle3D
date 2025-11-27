using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

public class WordleGame : MonoBehaviour
{
    [Header("Game Settings")]
    public int wordLength = 5;
    public int maxAttempts = 6;
    public float rotationDuration = 1f;

    [Header("References")]
    public GameObject cubePrefab;
    public Transform gridContainer;
    public TMP_Text messageText;
    public GameObject winPanel;
    public GameObject losePanel;

    [Header("Dictionary")]
    public string dictionaryURL = "https://raw.githubusercontent.com/Harrix/Russian-Nouns/main/dist/russian_nouns.txt";

    [Header("Word Lists")]
    [Tooltip("Список слов, которые будут загадываться")]
    public List<string> targetWordsList = new List<string>();
    [Tooltip("Разрешить ввод любых 5-буквенных слов")]
    public bool allowAny5LetterWord = true;

    [Header("Sound Effects")]
    public AudioSource audioSource;
    public AudioClip keyPressSound;

    private string targetWord;
    private List<List<GameObject>> letterCubes = new List<List<GameObject>>();
    private int currentRow;
    private int currentColumn;
    private bool gameEnded;
    private bool isAnimating;
    private HashSet<string> validWords = new HashSet<string>();
    private List<string> allWords = new List<string>();
    private bool dictionaryLoaded = false;

    IEnumerator Start()
    {
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }
        PrepareTargetWordsList();
        messageText.text = "Загрузка словаря...";

        yield return StartCoroutine(LoadDictionaryFromWeb());

        if (dictionaryLoaded)
        {
            InitializeGame();
            CreateGrid();
            messageText.text = "Введите слово";
        }
        else
        {
            messageText.text = "Ошибка загрузки словаря!";
        }
    }
    IEnumerator LoadDictionaryFromWeb()
    {
        using (UnityWebRequest webRequest = UnityWebRequest.Get(dictionaryURL))
        {
            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.ConnectionError ||
                webRequest.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.LogError("Ошибка: " + webRequest.error);
                dictionaryLoaded = false;
            }
            else
            {
                string dictionaryText = webRequest.downloadHandler.text;

                ProcessDictionary(dictionaryText);
                dictionaryLoaded = true;
            }
        }
    }
    void ProcessDictionary(string text)
    {
        string[] words = text.Split('\n');

        allWords = words
            .Select(word => word.Trim().ToUpper())
            .Where(word => word.Length == wordLength)
            .Where(word => word.All(char.IsLetter))
            .Distinct()
            .ToList();

        validWords = new HashSet<string>(allWords);

        Debug.Log($"Загружено русских слов: {allWords.Count}");
    }
    void PrepareTargetWordsList()
    {
        targetWordsList = targetWordsList
            .Select(word => word.Trim().ToUpper())
            .Where(word => word.Length == wordLength)
            .Where(word => word.All(char.IsLetter))
            .Distinct()
            .ToList();

        if (targetWordsList.Count == 0)
        {
            targetWordsList.AddRange(new string[]
            {
                "СЛОВО", "МЕТРО", "ПИЦЦА", "ЧАЙКА",
                "ВЕТЕР", "КНИГА", "ПЕСОК",
            });
            Debug.LogWarning("Используются слова по умолчанию");
        }
    }

    void InitializeGame()
    {
        targetWord = targetWordsList[Random.Range(0, targetWordsList.Count)];

        currentRow = 0;
        currentColumn = 0;
        gameEnded = false;
        isAnimating = false;
        messageText.text = "Введите слово";
    }

    void CreateGrid()
    {
        foreach (Transform child in gridContainer)
        {
            Destroy(child.gameObject);
        }

        letterCubes.Clear();

        for (int row = 0; row < maxAttempts; row++)
        {
            List<GameObject> rowCubes = new List<GameObject>();

            for (int col = 0; col < wordLength; col++)
            {
                GameObject cube = Instantiate(cubePrefab, gridContainer);
                cube.transform.localPosition = new Vector3(col * 1.2f, -row * 1.2f, 0);
                rowCubes.Add(cube);
            }

            letterCubes.Add(rowCubes);
        }
    }

    void Update()
    {
        if (gameEnded || isAnimating) return;

        if (Input.anyKeyDown)
        {
            string input = Input.inputString.ToUpper();

            input = ConvertEnglishToRussian(input);

            if (input.Length == 1 && char.IsLetter(input[0]))
            {
                PlaySound(keyPressSound);
                AddLetter(input[0]);
            }
            else if (Input.GetKeyDown(KeyCode.Backspace))
            {
                PlaySound(keyPressSound);
                DeleteLetter();
            }
            else if (Input.GetKeyDown(KeyCode.Return))
            {
                PlaySound(keyPressSound);
                SubmitWord();
            }
        }
    }
    void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }
    string ConvertEnglishToRussian(string input)
    {
        if (input.Length == 0) return input;

        Dictionary<char, char> keyMapping = new Dictionary<char, char>
        {
            {'Q', 'Й'}, {'W', 'Ц'}, {'E', 'У'}, {'R', 'К'}, {'T', 'Е'}, {'Y', 'Н'}, {'U', 'Г'},
            {'I', 'Ш'}, {'O', 'Щ'}, {'P', 'З'}, {'[', 'Х'}, {']', 'Ъ'}, {'A', 'Ф'}, {'S', 'Ы'},
            {'D', 'В'}, {'F', 'А'}, {'G', 'П'}, {'H', 'Р'}, {'J', 'О'}, {'K', 'Л'}, {'L', 'Д'},
            {';', 'Ж'}, {'\'', 'Э'}, {'Z', 'Я'}, {'X', 'Ч'}, {'C', 'С'}, {'V', 'М'}, {'B', 'И'},
            {'N', 'Т'}, {'M', 'Ь'}, {',', 'Б'}, {'.', 'Ю'}
        };

        char c = input[0];
        return keyMapping.ContainsKey(c) ? keyMapping[c].ToString() : c.ToString();
    }

    void AddLetter(char letter)
    {
        if (currentColumn >= wordLength) return;

        GameObject cube = letterCubes[currentRow][currentColumn];
        TMP_Text text = cube.GetComponentInChildren<TMP_Text>();
        text.text = letter.ToString();
        currentColumn++;
    }

    void DeleteLetter()
    {
        if (currentColumn <= 0) return;

        currentColumn--;
        GameObject cube = letterCubes[currentRow][currentColumn];
        TMP_Text text = cube.GetComponentInChildren<TMP_Text>();
        text.text = "";
    }
    void SubmitWord()
    {
        if (currentColumn < wordLength)
        {
            messageText.text = "Недостаточно букв!";
            return;
        }

        string guess = GetCurrentGuess();

        if (!validWords.Contains(guess))
        {
            messageText.text = "Слово не найдено в словаре!";
            return;
        }

        Color[] colors = CalculateColors(guess);
        StartCoroutine(AnimateRowRotation(colors));
    }
    string GetCurrentGuess()
    {
        string guess = "";
        for (int i = 0; i < wordLength; i++)
        {
            guess += letterCubes[currentRow][i].GetComponentInChildren<TMP_Text>().text;
        }
        return guess;
    }

    Color[] CalculateColors(string guess)
    {
        Color[] colors = new Color[wordLength];
        List<char> remainingLetters = new List<char>(targetWord.ToCharArray());

        for (int i = 0; i < wordLength; i++)
        {
            if (guess[i] == targetWord[i])
            {
                colors[i] = Color.green;
                remainingLetters.Remove(guess[i]);
            }
        }

        for (int i = 0; i < wordLength; i++)
        {
            if (colors[i] == Color.green) continue;

            if (remainingLetters.Contains(guess[i]))
            {
                colors[i] = Color.yellow;
                remainingLetters.Remove(guess[i]);
            }
            else
            {
                colors[i] = Color.gray;
            }
        }

        return colors;
    }

    IEnumerator AnimateRowRotation(Color[] colors)
    {
        isAnimating = true;
        messageText.text = "";
        List<GameObject> currentRowCubes = letterCubes[currentRow];

        Quaternion[] startRotations = new Quaternion[wordLength];
        for (int i = 0; i < wordLength; i++)
        {
            startRotations[i] = currentRowCubes[i].transform.rotation;
        }

        float elapsed = 0f;
        while (elapsed < rotationDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / rotationDuration;

            for (int i = 0; i < wordLength; i++)
            {
                float rotationAngle = 360f * progress;
                currentRowCubes[i].transform.rotation = startRotations[i] * Quaternion.Euler(0, rotationAngle, 0);
            }
            yield return null;
        }

        for (int i = 0; i < wordLength; i++)
        {
            currentRowCubes[i].transform.rotation = startRotations[i];
            SetCubeColor(currentRowCubes[i], colors[i]);
        }

        if (GetCurrentGuess() == targetWord)
        {
            ShowWinPanel();
        }
        else if (currentRow >= maxAttempts - 1)
        {
            ShowLosePanel();
        }
        else
        {
            currentRow++;
            currentColumn = 0;
        }

        isAnimating = false;
    }
    void ShowWinPanel()
    {
        gameEnded = true;
        winPanel.SetActive(true);
    }

    void ShowLosePanel()
    {
        gameEnded = true;
        losePanel.SetActive(true);
        messageText.text = "Загаданное слово: " + targetWord;
    }
    void SetCubeColor(GameObject cube, Color color)
    {
        Renderer renderer = cube.GetComponent<Renderer>();
        renderer.material.color = color;
    }
    public void RestartGame()
    {
        if (isAnimating) return;

        winPanel.SetActive(false);
        losePanel.SetActive(false);

        foreach (Transform child in gridContainer)
        {
            Destroy(child.gameObject);
        }

        InitializeGame();
        CreateGrid();
    }
}