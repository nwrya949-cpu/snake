using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class SnakeGame : MonoBehaviour
{
    [Header("Game Settings")]
    [SerializeField] private int cellSize = 30;
    [SerializeField] private float moveInterval = 0.15f;

    [Header("Colors")]
    [SerializeField] private Color snakeColor = Color.green;
    [SerializeField] private Color headColor = new Color(0f, 0.6f, 0f);
    [SerializeField] private Color foodColor = Color.red;
    [SerializeField] private Color backgroundColor = new Color(0.1f, 0.1f, 0.1f); // رنگ دیوارها و پس‌زمینه

    private List<Vector2Int> snake = new List<Vector2Int>();
    private List<Image> snakeImages = new List<Image>();

    // استفاده از صف (Queue) برای جلوگیری از گم شدن دستورات سریع کاربر
    private Queue<Vector2Int> inputQueue = new Queue<Vector2Int>();

    private Vector2Int direction = Vector2Int.right;
    private Vector2Int foodPosition;

    private Image foodImage;
    private Image backgroundBox; // نمایشگر دیوارهای منطقی بازی
    private Text gameOverText;
    private Text scoreText;
    private int score = 0;
    private RectTransform canvasRect;

    private int gridWidth;
    private int gridHeight;
    private float moveTimer;
    private bool isGameOver;

    private void Start()
    {
        SetupCanvas();
        SetupGrid();
        StartGame();
    }

    private void Update()
    {
        if (isGameOver)
        {
            if (Input.GetKeyDown(KeyCode.R))
                StartGame();
            return;
        }

        HandleInput();

        moveTimer += Time.deltaTime;
        if (moveTimer >= moveInterval)
        {
            moveTimer = 0f;
            MoveSnake();
        }
    }

    private void SetupCanvas()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
        }
        canvasRect = canvas.GetComponent<RectTransform>();

        // ساخت پس‌زمینه برای مشخص کردن دقیق دیوارها
        backgroundBox = CreateImage("Background", backgroundColor);
        backgroundBox.transform.SetAsFirstSibling(); // قرار دادن پس‌زمینه پشت همه اجزا

        foodImage = CreateImage("Food", foodColor);
        gameOverText = CreateText();
        scoreText = CreateScoreText();
        gameOverText.gameObject.SetActive(false);
    }

    private void SetupGrid()
    {
        if (canvasRect == null) return;

        // محاسبه ابعاد گرید منطقی
        gridWidth = Mathf.FloorToInt(canvasRect.rect.width / cellSize);
        gridHeight = Mathf.FloorToInt(canvasRect.rect.height / cellSize);

        // تنظیم اندازه پس‌زمینه تا لبه‌های دیوار دقیقاً مشخص باشند
        backgroundBox.rectTransform.sizeDelta = new Vector2(gridWidth * cellSize, gridHeight * cellSize);
        backgroundBox.rectTransform.anchoredPosition = Vector2.zero;
    }

    private void StartGame()
    {
        isGameOver = false;

        score = 0;
        if (scoreText != null)
            scoreText.text = score.ToString("D4");

        moveTimer = 0f;
        direction = Vector2Int.right;
        inputQueue.Clear(); // پاک کردن دستورات قبلی از صف
        gameOverText.gameObject.SetActive(false);

        foreach (var img in snakeImages) Destroy(img.gameObject);
        snakeImages.Clear();
        snake.Clear();

        int startX = gridWidth / 2;
        int startY = gridHeight / 2;

        for (int i = 0; i < 3; i++)
        {
            snake.Add(new Vector2Int(startX - i, startY));
            snakeImages.Add(CreateImage("SnakePart", i == 0 ? headColor : snakeColor));
        }

        SpawnFood();
        UpdateVisuals();
    }

    private void HandleInput()
    {
        // تشخیص آخرین جهتی که در صف ثبت شده برای جلوگیری از برگشت به عقب
        Vector2Int lastInput = inputQueue.Count > 0 ? inputQueue.ToArray()[inputQueue.Count - 1] : direction;

        if (Input.GetKeyDown(KeyCode.RightArrow) && lastInput != Vector2Int.left)
            inputQueue.Enqueue(Vector2Int.right);
        else if (Input.GetKeyDown(KeyCode.LeftArrow) && lastInput != Vector2Int.right)
            inputQueue.Enqueue(Vector2Int.left);
        else if (Input.GetKeyDown(KeyCode.UpArrow) && lastInput != Vector2Int.down)
            inputQueue.Enqueue(Vector2Int.up);
        else if (Input.GetKeyDown(KeyCode.DownArrow) && lastInput != Vector2Int.up)
            inputQueue.Enqueue(Vector2Int.down);
    }

    private void MoveSnake()
    {
        // اعمال دستورات کاربر از داخل صف
        if (inputQueue.Count > 0)
        {
            direction = inputQueue.Dequeue();
        }

        Vector2Int newHead = snake[0] + direction;

        // بررسی برخورد با دیوار یا بدن
        if (IsOutOfBounds(newHead) || IsHittingSelf(newHead))
        {
            GameOver();
            return;
        }

        bool ateFood = (newHead == foodPosition);
        snake.Insert(0, newHead);

        if (ateFood)
        {
            score += 10;
            scoreText.text = score.ToString("D4");

            snakeImages.Insert(0, CreateImage("SnakeHead", headColor));
            if (!SpawnFood())
            {
                gameOverText.text = "You Win!\nPress R to Restart";
                GameOver();
                return;
            }
        }
        else
        {
            snake.RemoveAt(snake.Count - 1);
            Image tailImg = snakeImages[snakeImages.Count - 1];
            snakeImages.RemoveAt(snakeImages.Count - 1);
            snakeImages.Insert(0, tailImg);
        }

        snakeImages[0].color = headColor;
        if (snakeImages.Count > 1) snakeImages[1].color = snakeColor;

        UpdateVisuals();
    }

    private bool IsOutOfBounds(Vector2Int pos)
    {
        return pos.x < 0 || pos.x >= gridWidth || pos.y < 0 || pos.y >= gridHeight;
    }

    private bool IsHittingSelf(Vector2Int pos)
    {
        // با حذف 1- از این قسمت، مار اگر به دم خودش هم بخورد قطعا می‌بازد (رفع باگ رد شدن از دم)
        for (int i = 0; i < snake.Count; i++)
        {
            // تنها زمانی که قطعه آخر (دم) در حال حرکت و جابجایی است برخورد با آن مجاز است
            if (i == snake.Count - 1 && pos != foodPosition) continue;

            if (snake[i] == pos) return true;
        }
        return false;
    }

    private bool SpawnFood()
    {
        // جلوگیری از ایجاد حلقه بی‌نهایت اگر بازی پر شده باشد
        int maxAttempts = gridWidth * gridHeight;
        for (int i = 0; i < maxAttempts; i++)
        {
            Vector2Int pos = new Vector2Int(Random.Range(0, gridWidth), Random.Range(0, gridHeight));
            if (!snake.Contains(pos))
            {
                foodPosition = pos;
                return true;
            }
        }
        return false;
    }

    private Image CreateImage(string objName, Color color)
    {
        GameObject obj = new GameObject(objName);
        obj.transform.SetParent(canvasRect, false);
        Image img = obj.AddComponent<Image>();
        img.color = color;
        img.rectTransform.sizeDelta = new Vector2(cellSize, cellSize);
        return img;
    }

    private Text CreateText()
    {
        GameObject obj = new GameObject("GameOverText");
        obj.transform.SetParent(canvasRect, false);
        Text txt = obj.AddComponent<Text>();

        // اصلاح ارور فونت قدیمی یونیتی با فونت پیش‌فرض سیستم
        txt.font = Font.CreateDynamicFontFromOSFont("Arial", 40);

        txt.fontSize = 40;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        txt.text = "Game Over!\nPress R to Restart";
        txt.rectTransform.sizeDelta = new Vector2(400, 150);

        // ایجاد یک حاشیه مشکی دور متن باخت تا روی بازی بهتر دیده شود
        Outline outline = obj.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(2, -2);

        return txt;
    }
   
    private  Text CreateScoreText()
    {
        GameObject obj = new GameObject("ScoreText");
        obj.transform.SetParent(canvasRect, false);

        Text txt = obj.AddComponent<Text>();
        txt.font = Font.CreateDynamicFontFromOSFont("Arial", 30);
        txt.fontSize = 30;
        txt.alignment = TextAnchor.MiddleLeft;
        txt.color = Color.white;
        txt.text = "0000";

        RectTransform rect = txt.rectTransform;
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(20, -20);
        rect.sizeDelta = new Vector2(200, 50);

        Outline outline = obj.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(2, -2);

        return txt;
    }


    private void UpdateVisuals()
    {
        if (canvasRect == null) return;

        float halfGridW = gridWidth * cellSize / 2f;
        float halfGridH = gridHeight * cellSize / 2f;

        for (int i = 0; i < snake.Count; i++)
        {
            snakeImages[i].rectTransform.anchoredPosition = new Vector2(
                (snake[i].x + 0.5f) * cellSize - halfGridW,
                (snake[i].y + 0.5f) * cellSize - halfGridH
            );
        }

        foodImage.rectTransform.anchoredPosition = new Vector2(
            (foodPosition.x + 0.5f) * cellSize - halfGridW,
            (foodPosition.y + 0.5f) * cellSize - halfGridH
        );
    }

    private void GameOver()
    {
        isGameOver = true;
        gameOverText.gameObject.SetActive(true);
        gameOverText.transform.SetAsLastSibling(); // آوردن متن باخت روی تمام اجزا
    }
}