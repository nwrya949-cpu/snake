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

    // سقف صف ورودی و سقف قدم در هر فریم؛ تا دستورهای قدیمی و لگ باعث جهش نشوند
    private const int MaxQueuedInputs = 3;
    private const int MaxStepsPerFrame = 3;
    private const float SwipeThreshold = 50f; // حداقل طول کشیدن انگشت برای تشخیص swipe (پیکسل)

    private const string GameOverMessage = "Game Over!\nPress R to Restart";
    private const string WinMessage = "You Win!\nPress R to Restart";
    private const string TooSmallMessage = "Window Too Small!\nPress R to Restart";

    private List<Vector2Int> snake = new List<Vector2Int>();
    private List<Image> snakeImages = new List<Image>();

    // استفاده از صف (Queue) برای جلوگیری از گم شدن دستورات سریع کاربر
    private Queue<Vector2Int> inputQueue = new Queue<Vector2Int>();

    private Vector2Int direction = Vector2Int.right;
    private Vector2Int foodPosition;

    private Image foodImage;
    private Image backgroundBox; // نمایشگر دیوارهای منطقی بازی
    private Text gameOverText;
    private Text pauseText;
    private Text scoreText;
    private int score = 0;
    private RectTransform canvasRect;

    private int gridWidth;
    private int gridHeight;
    private Vector2 lastCanvasSize;
    private float moveTimer;
    private bool isGameOver;
    private bool isPaused;

    // وضعیت لمس برای تشخیص swipe
    private Vector2 touchStartPosition;
    private bool isTouching;

    private void Start()
    {
        // گارد مقادیر نامعتبر Inspector
        cellSize = Mathf.Max(1, cellSize);
        moveInterval = Mathf.Max(0.01f, moveInterval);

        SetupCanvas();
        SetupGrid();
        StartGame();
    }

    private void Update()
    {
        // اگر اندازه پنجره/رزولوشن عوض شده باشد، زمین دوباره محاسبه می‌شود
        if (canvasRect != null && canvasRect.rect.size != lastCanvasSize)
            HandleResize();

        if (isGameOver)
        {
            if (Input.GetKeyDown(KeyCode.R) || IsTapStarted())
                StartGame();
            return;
        }

        if (Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape))
            SetPaused(!isPaused);

        if (isPaused)
        {
            if (Input.GetKeyDown(KeyCode.R))
                StartGame();
            return;
        }

        HandleInput();
        HandleTouchInput();

        moveTimer += Time.deltaTime;
        int steps = 0;
        while (moveTimer >= moveInterval && steps < MaxStepsPerFrame && !isGameOver)
        {
            // کم‌کردن interval به‌جای صفرکردن تایمر، سرعت حرکت را دقیق‌تر نگه می‌دارد
            moveTimer -= moveInterval;
            MoveSnake();
            steps++;
        }

        // اگر لگ طولانی بوده، زمان اضافه دور ریخته می‌شود تا مار ناگهان جهش نکند
        if (moveTimer >= moveInterval)
            moveTimer = 0f;
    }

    private void SetPaused(bool paused)
    {
        isPaused = paused;
        if (pauseText != null)
        {
            pauseText.gameObject.SetActive(isPaused);
            if (isPaused)
                pauseText.transform.SetAsLastSibling(); // آوردن متن توقف روی تمام اجزا
        }
    }

    private bool IsTapStarted()
    {
        return Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began;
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
        pauseText = CreatePauseText();
        scoreText = CreateScoreText();
        if (gameOverText != null)
            gameOverText.gameObject.SetActive(false);
        if (pauseText != null)
            pauseText.gameObject.SetActive(false);
    }

    private void SetupGrid()
    {
        if (canvasRect == null) return;

        // محاسبه ابعاد گرید منطقی
        gridWidth = Mathf.Max(1, Mathf.FloorToInt(canvasRect.rect.width / cellSize));
        gridHeight = Mathf.Max(1, Mathf.FloorToInt(canvasRect.rect.height / cellSize));
        lastCanvasSize = canvasRect.rect.size;

        // تنظیم اندازه پس‌زمینه تا لبه‌های دیوار دقیقاً مشخص باشند
        if (backgroundBox != null)
        {
            backgroundBox.rectTransform.sizeDelta = new Vector2(gridWidth * cellSize, gridHeight * cellSize);
            backgroundBox.rectTransform.anchoredPosition = Vector2.zero;
        }
    }

    // بعد از تغییر اندازه پنجره، مار با جابه‌جایی متناسب داخل زمین جدید می‌ماند؛
    // اگر بدن مار اصلاً در زمین جدید جا نشود، بازی به‌صورت امن تمام می‌شود.
    private void HandleResize()
    {
        int oldWidth = gridWidth;
        int oldHeight = gridHeight;

        SetupGrid();

        if (snake.Count == 0 || oldWidth <= 0 || oldHeight <= 0)
        {
            UpdateVisuals();
            return;
        }

        // محدوده فعلی بدن مار
        int minX = snake[0].x, maxX = snake[0].x;
        int minY = snake[0].y, maxY = snake[0].y;
        foreach (Vector2Int part in snake)
        {
            minX = Mathf.Min(minX, part.x);
            maxX = Mathf.Max(maxX, part.x);
            minY = Mathf.Min(minY, part.y);
            maxY = Mathf.Max(maxY, part.y);
        }

        bool fits = (maxX - minX) < gridWidth && (maxY - minY) < gridHeight;
        if (fits)
        {
            // جابه‌جایی متناسب با اندازه جدید، بدون تغییر شکل بدن مار
            int desiredMinX = Mathf.RoundToInt(minX * (float)gridWidth / oldWidth);
            int desiredMinY = Mathf.RoundToInt(minY * (float)gridHeight / oldHeight);
            int shiftX = Mathf.Clamp(desiredMinX - minX, -minX, (gridWidth - 1) - maxX);
            int shiftY = Mathf.Clamp(desiredMinY - minY, -minY, (gridHeight - 1) - maxY);
            for (int i = 0; i < snake.Count; i++)
                snake[i] += new Vector2Int(shiftX, shiftY);
        }
        else
        {
            // فقط برای نمایش، قطعه‌ها داخل زمین جدید نگه داشته می‌شوند
            for (int i = 0; i < snake.Count; i++)
            {
                snake[i] = new Vector2Int(
                    Mathf.Clamp(snake[i].x, 0, gridWidth - 1),
                    Mathf.Clamp(snake[i].y, 0, gridHeight - 1));
            }
        }

        // غذای قبلی متناسب جابه‌جا می‌شود؛ اگر روی بدن افتاد، جای تازه می‌گیرد
        foodPosition = new Vector2Int(
            Mathf.Clamp(Mathf.RoundToInt(foodPosition.x * (float)gridWidth / oldWidth), 0, gridWidth - 1),
            Mathf.Clamp(Mathf.RoundToInt(foodPosition.y * (float)gridHeight / oldHeight), 0, gridHeight - 1));

        UpdateVisuals();

        if (!fits)
        {
            if (!isGameOver)
            {
                if (gameOverText != null)
                    gameOverText.text = TooSmallMessage;
                GameOver();
            }
            return;
        }

        if (snake.Contains(foodPosition) && !SpawnFood() && !isGameOver)
        {
            if (gameOverText != null)
                gameOverText.text = WinMessage;
            GameOver();
            return;
        }

        UpdateVisuals();
    }

    private void StartGame()
    {
        isGameOver = false;
        isPaused = false;

        score = 0;
        if (scoreText != null)
            scoreText.text = score.ToString("D4");

        moveTimer = 0f;
        direction = Vector2Int.right;
        inputQueue.Clear(); // پاک کردن دستورات قبلی از صف
        isTouching = false;

        // متن پایان بازی همیشه به حالت پیش‌فرض برمی‌گردد تا بعد از برد،
        // باخت بعدی اشتباهاً «You Win!» نشان ندهد
        if (gameOverText != null)
        {
            gameOverText.text = GameOverMessage;
            gameOverText.gameObject.SetActive(false);
        }
        if (pauseText != null)
            pauseText.gameObject.SetActive(false);

        foreach (var img in snakeImages) Destroy(img.gameObject);
        snakeImages.Clear();
        snake.Clear();

        int startX = Mathf.Clamp(gridWidth / 2, 2, Mathf.Max(2, gridWidth - 1));
        int startY = Mathf.Clamp(gridHeight / 2, 0, Mathf.Max(0, gridHeight - 1));

        for (int i = 0; i < 3; i++)
        {
            snake.Add(new Vector2Int(startX - i, startY));
            snakeImages.Add(CreateImage("SnakePart", i == 0 ? headColor : snakeColor));
        }

        if (!SpawnFood())
        {
            if (gameOverText != null)
                gameOverText.text = TooSmallMessage;
            GameOver();
        }

        UpdateVisuals();
    }

    private void HandleInput()
    {
        // کلیدهای جهت‌دار و WASD هر دو پشتیبانی می‌شوند
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
            TryQueueDirection(Vector2Int.right);
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
            TryQueueDirection(Vector2Int.left);
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            TryQueueDirection(Vector2Int.up);
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            TryQueueDirection(Vector2Int.down);
    }

    private void HandleTouchInput()
    {
        if (Input.touchCount == 0)
        {
            isTouching = false;
            return;
        }

        Touch touch = Input.GetTouch(0);
        if (touch.phase == TouchPhase.Began)
        {
            touchStartPosition = touch.position;
            isTouching = true;
        }
        else if (isTouching && (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Ended))
        {
            Vector2 delta = touch.position - touchStartPosition;
            if (delta.magnitude >= SwipeThreshold)
            {
                // جهت غالب swipe تعیین می‌شود
                if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                    TryQueueDirection(delta.x > 0 ? Vector2Int.right : Vector2Int.left);
                else
                    TryQueueDirection(delta.y > 0 ? Vector2Int.up : Vector2Int.down);

                // مبدأ swipe تازه می‌شود تا کشیدن ادامه‌دار، جهت بعدی را هم بگیرد
                touchStartPosition = touch.position;
            }

            if (touch.phase == TouchPhase.Ended)
                isTouching = false;
        }
        else if (touch.phase == TouchPhase.Canceled)
        {
            isTouching = false;
        }
    }

    private void TryQueueDirection(Vector2Int newDirection)
    {
        // صف سقف دارد تا دستورهای قدیمی، کنترل مار را با تأخیر مواجه نکنند
        if (inputQueue.Count >= MaxQueuedInputs)
            return;

        // تشخیص آخرین جهتی که در صف ثبت شده برای جلوگیری از برگشت به عقب
        Vector2Int lastInput = inputQueue.Count > 0 ? inputQueue.ToArray()[inputQueue.Count - 1] : direction;

        // جهت تکراری و برگشت مستقیم به عقب هر دو نادیده گرفته می‌شوند
        if (newDirection == lastInput || newDirection == -lastInput)
            return;

        inputQueue.Enqueue(newDirection);
    }

    private void MoveSnake()
    {
        if (snake.Count == 0)
            return;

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
            if (scoreText != null)
                scoreText.text = score.ToString("D4");

            snakeImages.Insert(0, CreateImage("SnakeHead", headColor));
            if (!SpawnFood())
            {
                if (gameOverText != null)
                    gameOverText.text = WinMessage;
                GameOver();
                UpdateVisuals();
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
        // انتخاب قطعی از بین خانه‌های خالی؛ فقط وقتی هیچ خانه خالی نیست false برمی‌گردد
        // تا نزدیک پرشدن صفحه، برد اشتباه اعلام نشود
        List<Vector2Int> emptyCells = new List<Vector2Int>();
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                Vector2Int pos = new Vector2Int(x, y);
                if (!snake.Contains(pos))
                    emptyCells.Add(pos);
            }
        }

        if (emptyCells.Count == 0)
            return false;

        foodPosition = emptyCells[Random.Range(0, emptyCells.Count)];
        return true;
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

    // اگر فونت Arial سیستمی در دسترس نبود، فونت داخلی یونیتی استفاده می‌شود
    private Font GetFont(int size)
    {
        Font font = Font.CreateDynamicFontFromOSFont("Arial", size);
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return font;
    }

    private Text CreateCenterText(string objName, string message)
    {
        GameObject obj = new GameObject(objName);
        obj.transform.SetParent(canvasRect, false);
        Text txt = obj.AddComponent<Text>();

        // اصلاح ارور فونت قدیمی یونیتی با فونت پیش‌فرض سیستم
        txt.font = GetFont(40);

        txt.fontSize = 40;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        txt.text = message;
        txt.rectTransform.sizeDelta = new Vector2(600, 200);

        // ایجاد یک حاشیه مشکی دور متن تا روی بازی بهتر دیده شود
        Outline outline = obj.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(2, -2);

        return txt;
    }

    private Text CreateText()
    {
        return CreateCenterText("GameOverText", GameOverMessage);
    }

    private Text CreatePauseText()
    {
        return CreateCenterText("PauseText", "Paused\nP / Esc to Resume\nR to Restart");
    }

    private Text CreateScoreText()
    {
        GameObject obj = new GameObject("ScoreText");
        obj.transform.SetParent(canvasRect, false);

        Text txt = obj.AddComponent<Text>();
        txt.font = GetFont(30);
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

        for (int i = 0; i < snake.Count && i < snakeImages.Count; i++)
        {
            snakeImages[i].rectTransform.anchoredPosition = new Vector2(
                (snake[i].x + 0.5f) * cellSize - halfGridW,
                (snake[i].y + 0.5f) * cellSize - halfGridH
            );
        }

        if (foodImage != null)
        {
            foodImage.rectTransform.anchoredPosition = new Vector2(
                (foodPosition.x + 0.5f) * cellSize - halfGridW,
                (foodPosition.y + 0.5f) * cellSize - halfGridH
            );
        }
    }

    private void GameOver()
    {
        isGameOver = true;
        isPaused = false;
        if (pauseText != null)
            pauseText.gameObject.SetActive(false);
        if (gameOverText != null)
        {
            gameOverText.gameObject.SetActive(true);
            gameOverText.transform.SetAsLastSibling(); // آوردن متن باخت روی تمام اجزا
        }
    }
}
