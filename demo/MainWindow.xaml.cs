using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace WpfTetris
{
    public partial class MainWindow : Window
    {
        // 游戏常量
        private const int TetrisWidth = 10;
        private const int TetrisHeight = 16;
        private const int BlockSize = 25;

        // 游戏状态
        private int score = 0;
        private int level = 1; // 最大等级: 9
        private bool isGameRunning = false;
        private bool isGamePaused = false;
        private bool isGameOver = false;

        // 方块定义
        private readonly bool[][,] figures = new bool[7][,]
        {
            // I
            new bool[,]
            {
                { true, true, true, true }
            },
            // J
            new bool[,]
            {
                { true, true, true },
                { false, false, true }
            },
            // L
            new bool[,]
            {
                { true, true, true },
                { true, false, false }
            },
            // O
            new bool[,]
            {
                { true, true },
                { true, true }
            },
            // S
            new bool[,]
            {
                { false, true, true },
                { true, true, false }
            },
            // T
            new bool[,]
            {
                { true, true, true },
                { false, true, false }
            },
            // Z
            new bool[,]
            {
                { true, true, false },
                { false, true, true }
            }
        };

        // 方块颜色
        private readonly Color[] blockColors = new Color[]
        {
            Colors.Cyan,      // I
            Colors.Blue,      // J
            Colors.Orange,    // L
            Colors.Yellow,    // O
            Colors.Green,     // S
            Colors.Purple,    // T
            Colors.Red        // Z
        };

        // 当前游戏状态
        private bool[,] currentFigure;
        private int currentFigureRow = 0;
        private int currentFigureCol = 4;
        private int currentFigureType = 0;

        private bool[,] nextFigure;
        private int nextFigureType = 0;

        private readonly bool[,] gameState = new bool[TetrisHeight, TetrisWidth];
        private readonly Random random = new Random();

        // 游戏计时器
        private DispatcherTimer gameTimer;

        // 得分系统
        private readonly int[] scorePerLines = { 10, 30, 50, 80 };
        private readonly int[] speedPerLevel = { 800, 700, 600, 500, 400, 300, 200, 100, 50 };

        // 视觉元素
        private Rectangle[,] gridCells;
        private List<Rectangle> currentFigureRectangles = new List<Rectangle>();
        private List<Rectangle> nextFigureRectangles = new List<Rectangle>();

        public MainWindow()
        {
            InitializeComponent();
            InitializeGame();
        }

        private void InitializeGame()
        {
            // 初始化游戏网格
            InitializeGrid();

            // 初始化游戏计时器
            gameTimer = new DispatcherTimer();
            gameTimer.Tick += GameTimer_Tick;

            // 生成第一个方块
            GenerateNewFigure();

            // 更新UI
            UpdateUI();
        }

        private void InitializeGrid()
        {
            // 清空画布
            GameCanvas.Children.Clear();

            // 创建网格单元格
            gridCells = new Rectangle[TetrisHeight, TetrisWidth];

            // 绘制网格线
            for (int i = 0; i <= TetrisWidth; i++)
            {
                Line verticalLine = new Line
                {
                    X1 = i * BlockSize,
                    Y1 = 0,
                    X2 = i * BlockSize,
                    Y2 = TetrisHeight * BlockSize,
                    Stroke = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)),
                    StrokeThickness = 0.5
                };
                GameCanvas.Children.Add(verticalLine);
            }

            for (int i = 0; i <= TetrisHeight; i++)
            {
                Line horizontalLine = new Line
                {
                    X1 = 0,
                    Y1 = i * BlockSize,
                    X2 = TetrisWidth * BlockSize,
                    Y2 = i * BlockSize,
                    Stroke = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)),
                    StrokeThickness = 0.5
                };
                GameCanvas.Children.Add(horizontalLine);
            }

            // 初始化网格单元格
            for (int row = 0; row < TetrisHeight; row++)
            {
                for (int col = 0; col < TetrisWidth; col++)
                {
                    Rectangle cell = new Rectangle
                    {
                        Width = BlockSize,
                        Height = BlockSize,
                        Fill = Brushes.Transparent,
                        Stroke = Brushes.Transparent,
                        StrokeThickness = 1
                    };

                    Canvas.SetLeft(cell, col * BlockSize);
                    Canvas.SetTop(cell, row * BlockSize);

                    gridCells[row, col] = cell;
                    GameCanvas.Children.Add(cell);
                }
            }

            // 设置画布大小
            GameCanvas.Width = TetrisWidth * BlockSize;
            GameCanvas.Height = TetrisHeight * BlockSize;
        }

        private void GenerateNewFigure()
        {
            currentFigureType = nextFigureType;
            currentFigure = (bool[,])figures[currentFigureType].Clone();

            // 生成下一个方块
            nextFigureType = random.Next(0, figures.Length);
            nextFigure = figures[nextFigureType];

            currentFigureRow = 0;
            currentFigureCol = TetrisWidth / 2 - currentFigure.GetLength(1) / 2;

            // 关键修复：立即检查生成位置是否合法（是否与已有方块重叠）
            // 如果刚生成就发生碰撞，说明游戏结束
            if (CollisionDetectionAt(currentFigureRow, currentFigureCol))
            {
                GameOver();
                return; // 游戏结束，不再继续
            }

            UpdateNextBlockPreview();
        }

        private void UpdateNextBlockPreview()
        {
            // 清空预览区域
            NextBlockCanvas.Children.Clear();
            nextFigureRectangles.Clear();

            int rows = nextFigure.GetLength(0);
            int cols = nextFigure.GetLength(1);

            // 计算居中位置
            double offsetX = (NextBlockCanvas.Width - cols * BlockSize * 0.7) / 2;
            double offsetY = (NextBlockCanvas.Height - rows * BlockSize * 0.7) / 2;

            // 绘制预览方块
            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    if (nextFigure[row, col])
                    {
                        Rectangle rect = new Rectangle
                        {
                            Width = BlockSize * 0.7,
                            Height = BlockSize * 0.7,
                            Fill = new SolidColorBrush(blockColors[nextFigureType]),
                            Stroke = new SolidColorBrush(Color.FromArgb(100, 255, 255, 255)),
                            StrokeThickness = 1,
                            RadiusX = 3,
                            RadiusY = 3
                        };

                        Canvas.SetLeft(rect, offsetX + col * BlockSize * 0.7);
                        Canvas.SetTop(rect, offsetY + row * BlockSize * 0.7);

                        NextBlockCanvas.Children.Add(rect);
                        nextFigureRectangles.Add(rect);
                    }
                }
            }
        }

        // 辅助方法：在指定位置检测碰撞
        private bool CollisionDetectionAt(int testRow, int testCol)
        {
            // 1. 检查是否触碰左右边界
            if (testCol < 0 || testCol + currentFigure.GetLength(1) > TetrisWidth)
            {
                return true; // 碰到左右墙壁
            }

            // 2. 检查是否触碰底部边界
            if (testRow + currentFigure.GetLength(0) > TetrisHeight)
            {
                return true; // 碰到地板
            }

            // 3. 检查是否与已放置的方块重叠
            for (int figRow = 0; figRow < currentFigure.GetLength(0); figRow++)
            {
                for (int figCol = 0; figCol < currentFigure.GetLength(1); figCol++)
                {
                    // 只有当前方块的实体部分才需要检查
                    if (currentFigure[figRow, figCol])
                    {
                        int boardRow = testRow + figRow;
                        int boardCol = testCol + figCol;

                        // 检查行是否在有效范围内
                        if (boardRow >= 0 && boardRow < TetrisHeight && boardCol >= 0 && boardCol < TetrisWidth)
                        {
                            // 如果游戏状态数组中这个位置已经有方块，则发生碰撞
                            if (gameState[boardRow, boardCol])
                            {
                                return true;
                            }
                        }
                        // 如果 boardRow < 0，说明方块还有部分在顶部"上方"，是允许的
                    }
                }
            }

            return false; // 没有碰撞
        }

        private void PlaceCurrentFigure()
        {
            for (int figRow = 0; figRow < currentFigure.GetLength(0); figRow++)
            {
                for (int figCol = 0; figCol < currentFigure.GetLength(1); figCol++)
                {
                    int row = currentFigureRow + figRow;
                    int col = currentFigureCol + figCol;

                    if (currentFigure[figRow, figCol])
                    {
                        if (row >= 0 && row < TetrisHeight && col >= 0 && col < TetrisWidth)
                        {
                            gameState[row, col] = true;
                        }
                    }
                }
            }
        }

        private int CheckForFullLines()
        {
            int linesRemoved = 0;
            List<int> fullLines = new List<int>();

            // 查找满行
            for (int row = 0; row < TetrisHeight; row++)
            {
                bool isFullLine = true;
                for (int col = 0; col < TetrisWidth; col++)
                {
                    if (!gameState[row, col])
                    {
                        isFullLine = false;
                        break;
                    }
                }

                if (isFullLine)
                {
                    fullLines.Add(row);
                    linesRemoved++;
                }
            }

            // 移除满行并移动上面的行
            foreach (int row in fullLines)
            {
                for (int r = row; r > 0; r--)
                {
                    for (int col = 0; col < TetrisWidth; col++)
                    {
                        gameState[r, col] = gameState[r - 1, col];
                    }
                }

                // 清空第一行
                for (int col = 0; col < TetrisWidth; col++)
                {
                    gameState[0, col] = false;
                }
            }

            return linesRemoved;
        }

        private void UpdateGameField()
        {
            // 更新已放置的方块
            for (int row = 0; row < TetrisHeight; row++)
            {
                for (int col = 0; col < TetrisWidth; col++)
                {
                    if (gameState[row, col])
                    {
                        gridCells[row, col].Fill = new SolidColorBrush(Color.FromArgb(200, 100, 100, 100));
                        gridCells[row, col].Stroke = new SolidColorBrush(Color.FromArgb(100, 255, 255, 255));
                    }
                    else
                    {
                        gridCells[row, col].Fill = Brushes.Transparent;
                        gridCells[row, col].Stroke = Brushes.Transparent;
                    }
                }
            }

            // 移除当前方块的视觉表示
            foreach (Rectangle rect in currentFigureRectangles)
            {
                GameCanvas.Children.Remove(rect);
            }
            currentFigureRectangles.Clear();

            // 绘制当前下落的方块
            for (int figRow = 0; figRow < currentFigure.GetLength(0); figRow++)
            {
                for (int figCol = 0; figCol < currentFigure.GetLength(1); figCol++)
                {
                    if (currentFigure[figRow, figCol])
                    {
                        int row = currentFigureRow + figRow;
                        int col = currentFigureCol + figCol;

                        if (row >= 0 && row < TetrisHeight && col >= 0 && col < TetrisWidth)
                        {
                            Rectangle rect = new Rectangle
                            {
                                Width = BlockSize,
                                Height = BlockSize,
                                Fill = new SolidColorBrush(blockColors[currentFigureType]),
                                Stroke = new SolidColorBrush(Color.FromArgb(150, 255, 255, 255)),
                                StrokeThickness = 1,
                                RadiusX = 2,
                                RadiusY = 2
                            };

                            Canvas.SetLeft(rect, col * BlockSize);
                            Canvas.SetTop(rect, row * BlockSize);

                            GameCanvas.Children.Add(rect);
                            currentFigureRectangles.Add(rect);
                        }
                    }
                }
            }
        }

        private void UpdateUI()
        {
            ScoreText.Text = score.ToString();
            LevelText.Text = level.ToString();
        }

        private void GameTimer_Tick(object sender, EventArgs e)
        {
            if (isGameRunning && !isGamePaused && !isGameOver)
            {
                GameLoop();
            }
        }

        private void GameLoop()
        {
            // 检查如果下落一格是否会碰撞
            if (CollisionDetectionAt(currentFigureRow + 1, currentFigureCol))
            {
                // 如果下落一格会碰撞，则把当前方块固定住
                PlaceCurrentFigure();
                int removedLines = CheckForFullLines();

                if (removedLines > 0)
                {
                    score += scorePerLines[removedLines - 1] * level;
                    level = score / 1000 + 1;
                    if (level > 9) level = 9;
                    gameTimer.Interval = TimeSpan.FromMilliseconds(speedPerLevel[level - 1]);
                }

                GenerateNewFigure();
            }
            else
            {
                // 不会碰撞，正常下落
                currentFigureRow++;
            }

            UpdateGameField();
            UpdateUI();
        }

        private void RotateFigure()
        {
            if (currentFigureType == 3) return; // O方块不旋转

            int rows = currentFigure.GetLength(0);
            int cols = currentFigure.GetLength(1);
            bool[,] rotated = new bool[cols, rows];

            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                    rotated[j, rows - 1 - i] = currentFigure[i, j];

            bool[,] original = currentFigure;
            currentFigure = rotated;

            // 旋转后立即检测碰撞，如果碰撞则恢复
            if (CollisionDetectionAt(currentFigureRow, currentFigureCol))
            {
                currentFigure = original;
            }
            else
            {
                UpdateGameField();
            }
        }

        private void GameOver()
        {
            isGameRunning = false;
            isGameOver = true;
            gameTimer.Stop();

            GameOverPanel.Visibility = Visibility.Visible;
        }

        private void StartGame()
        {
            if (isGameOver)
            {
                RestartGame();
                return;
            }

            isGameRunning = true;
            isGamePaused = false;
            isGameOver = false;

            GameOverPanel.Visibility = Visibility.Collapsed;

            gameTimer.Interval = TimeSpan.FromMilliseconds(speedPerLevel[level - 1]);
            gameTimer.Start();

            StartButton.Content = "重新开始";
            PauseButton.Content = "暂停";
        }

        private void PauseGame()
        {
            if (!isGameRunning || isGameOver)
                return;

            isGamePaused = !isGamePaused;

            if (isGamePaused)
            {
                gameTimer.Stop();
                PauseButton.Content = "继续";
            }
            else
            {
                gameTimer.Start();
                PauseButton.Content = "暂停";
            }
        }

        private void RestartGame()
        {
            // 重置游戏状态
            score = 0;
            level = 1;
            isGameRunning = false;
            isGamePaused = false;
            isGameOver = false;

            // 清空游戏区域
            for (int row = 0; row < TetrisHeight; row++)
            {
                for (int col = 0; col < TetrisWidth; col++)
                {
                    gameState[row, col] = false;
                }
            }

            // 生成新方块
            GenerateNewFigure();

            // 更新UI
            UpdateGameField();
            UpdateUI();

            GameOverPanel.Visibility = Visibility.Collapsed;
            StartButton.Content = "开始游戏";
            PauseButton.Content = "暂停";
        }

        private void MoveLeft()
        {
            if (CollisionDetectionAt(currentFigureRow, currentFigureCol - 1) == false)
            {
                currentFigureCol--;
                UpdateGameField();
            }
        }

        private void MoveRight()
        {
            if (CollisionDetectionAt(currentFigureRow, currentFigureCol + 1) == false)
            {
                currentFigureCol++;
                UpdateGameField();
            }
        }

        private void MoveDown()
        {
            if (!CollisionDetectionAt(currentFigureRow + 1, currentFigureCol))
            {
                currentFigureRow++;
                UpdateGameField();
            }
        }

        private void HardDrop()
        {
            // 一直向下移动直到碰撞
            while (!CollisionDetectionAt(currentFigureRow + 1, currentFigureCol))
            {
                currentFigureRow++;
            }
            UpdateGameField();

            // 固定方块并检查消行
            PlaceCurrentFigure();
            int removedLines = CheckForFullLines();
            if (removedLines > 0)
            {
                score += scorePerLines[removedLines - 1] * level;
                level = score / 1000 + 1;
                if (level > 9) level = 9;
                gameTimer.Interval = TimeSpan.FromMilliseconds(speedPerLevel[level - 1]);
            }
            GenerateNewFigure();
            UpdateUI();
        }

        // 事件处理程序
        private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (!isGameRunning || isGamePaused || isGameOver)
                return;

            switch (e.Key)
            {
                case System.Windows.Input.Key.Left:
                    MoveLeft();
                    break;
                case System.Windows.Input.Key.Right:
                    MoveRight();
                    break;
                case System.Windows.Input.Key.Up:
                    RotateFigure();
                    UpdateGameField();
                    break;
                case System.Windows.Input.Key.Down:
                    MoveDown();
                    break;
                case System.Windows.Input.Key.Space:
                    HardDrop();
                    break;
                case System.Windows.Input.Key.P:
                    PauseGame();
                    break;
            }
        }

        private void StartButton_Click(object sender, RoutedEventArgs e)
        {
            StartGame();
        }

        private void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            PauseGame();
        }

        private void RestartButton_Click(object sender, RoutedEventArgs e)
        {
            RestartGame();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateGameField();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (gameTimer != null)
            {
                gameTimer.Stop();
            }
        }
    }
}