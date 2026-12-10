using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Media;
using System.Windows.Forms;

namespace CyberVaultEscape
{
    public partial class Form1 : Form
    {
        private const int HudHeight = 54;
        private const int Rows = 14;
        private const int Cols = 24;

        // 0 = Path, 1 = Wall, 2 = Ball
        private readonly int[,] baseMap =
        {
            {1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1},
            {1,0,0,0,0,1,0,0,0,0,0,1,0,2,0,0,0,0,1,0,0,0,0,1},
            {1,0,1,1,0,1,0,1,1,1,0,1,0,1,1,1,1,0,1,0,1,1,0,1},
            {1,0,1,0,0,0,0,0,0,1,0,0,0,0,0,0,1,0,0,0,0,1,0,1},
            {1,0,1,0,1,1,1,1,0,1,1,1,0,1,1,0,1,1,1,1,0,1,0,1},
            {1,0,0,0,0,0,2,1,0,0,0,0,0,1,0,0,0,0,0,0,0,0,0,1},
            {1,1,1,0,1,0,1,1,1,0,1,1,1,1,0,1,1,1,0,1,0,1,1,1},
            {1,0,0,0,1,0,0,0,0,0,0,0,0,0,0,0,0,1,0,0,0,0,0,1},
            {1,0,1,1,1,1,1,0,1,1,1,0,1,1,1,1,0,1,1,1,1,1,0,1},
            {1,0,0,0,0,0,1,0,0,2,1,0,0,0,0,1,0,0,0,0,0,0,0,1},
            {1,0,1,1,1,0,1,1,1,0,1,1,1,1,0,1,1,1,0,1,1,1,0,1},
            {1,0,1,0,0,0,0,0,1,0,0,0,0,1,0,0,0,0,0,1,0,0,0,1},
            {1,0,0,0,1,1,1,0,0,0,1,1,0,0,0,1,1,1,0,0,0,1,0,1},
            {1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1}
        };

        private int[,] map;
        private Point player;
        private Point currentDir = new Point(1, 0);
        private Point nextDir = new Point(1, 0);

        private List<Point> snakeBody;
        private readonly Random rng = new Random();

        private int score;
        private int ballsCollected;
        private bool gameOver;

        private int tileSize;
        private int boardOffsetX;
        private int boardOffsetY;

        private System.Windows.Forms.Timer playerTimer;
        private System.Windows.Forms.Timer snakeTimer;
        private Button playAgainButton;

        public Form1()
        {
            InitializeComponent();
            KeyPreview = true;
            DoubleBuffered = true;
            Text = "Child vs Snake - Endless Maze";
            WindowState = FormWindowState.Maximized;

            CreatePlayAgainButton();
            UpdateLayoutMetrics();

            playerTimer = new System.Windows.Forms.Timer();
            playerTimer.Interval = 145;
            playerTimer.Tick += PlayerTimer_Tick;

            snakeTimer = new System.Windows.Forms.Timer();
            snakeTimer.Interval = 250;
            snakeTimer.Tick += SnakeTimer_Tick;

            Resize += Form1_Resize;
            KeyDown += Form1_KeyDown;
            Paint += Form1_Paint;

            ResetGame();
            StartTimers();
        }

        private void Form1_Resize(object sender, EventArgs e)
        {
            UpdateLayoutMetrics();
            PositionPlayAgainButton();
            Invalidate();
        }

        private void UpdateLayoutMetrics()
        {
            int availWidth = Math.Max(400, ClientSize.Width - 40);
            int availHeight = Math.Max(300, ClientSize.Height - HudHeight - 30);

            tileSize = Math.Max(20, Math.Min(availWidth / Cols, availHeight / Rows));

            int gridWidth = Cols * tileSize;
            int gridHeight = Rows * tileSize;

            boardOffsetX = (ClientSize.Width - gridWidth) / 2;
            boardOffsetY = HudHeight + ((ClientSize.Height - HudHeight) - gridHeight) / 2;
        }

        private void CreatePlayAgainButton()
        {
            playAgainButton = new Button
            {
                Text = "Play Again",
                Size = new Size(210, 48),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                BackColor = Color.FromArgb(46, 204, 113),
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Visible = false
            };
            playAgainButton.FlatAppearance.BorderSize = 0;
            PositionPlayAgainButton();
            playAgainButton.Click += (s, e) => RestartGame();
            Controls.Add(playAgainButton);
        }

        private void PositionPlayAgainButton()
        {
            if (playAgainButton == null) return;
            playAgainButton.Location = new Point(
                (ClientSize.Width - playAgainButton.Width) / 2,
                (ClientSize.Height / 2) + 35
            );
        }

        private void StartTimers()
        {
            playerTimer.Start();
            snakeTimer.Start();
        }

        private void StopTimers()
        {
            playerTimer.Stop();
            snakeTimer.Stop();
        }

        private void RestartGame()
        {
            ResetGame();
            playAgainButton.Visible = false;
            StartTimers();
            Focus();
            Invalidate();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
        }

        private void ResetGame()
        {
            map = new int[Rows, Cols];
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    map[r, c] = baseMap[r, c];
                }
            }

            player = new Point(1, 1);
            currentDir = new Point(1, 0);
            nextDir = new Point(1, 0);

            snakeBody = new List<Point>
            {
                new Point(Cols - 2, 1),
                new Point(Cols - 2, 2),
                new Point(Cols - 2, 3)
            };

            score = 0;
            ballsCollected = 0;
            gameOver = false;
        }

        private void SpawnNewBall()
        {
            List<Point> freeTiles = new List<Point>();

            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    Point candidate = new Point(c, r);
                    if (map[r, c] == 0 && candidate != player && !snakeBody.Contains(candidate))
                    {
                        freeTiles.Add(candidate);
                    }
                }
            }

            if (freeTiles.Count > 0)
            {
                Point chosen = freeTiles[rng.Next(freeTiles.Count)];
                map[chosen.Y, chosen.X] = 2;
            }
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (gameOver)
            {
                if (e.KeyCode == Keys.R)
                {
                    RestartGame();
                }
                return;
            }

            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.W)
                nextDir = new Point(0, -1);
            else if (e.KeyCode == Keys.Down || e.KeyCode == Keys.S)
                nextDir = new Point(0, 1);
            else if (e.KeyCode == Keys.Left || e.KeyCode == Keys.A)
                nextDir = new Point(-1, 0);
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.D)
                nextDir = new Point(1, 0);
        }

        private bool CanMove(Point pos, Point dir)
        {
            int nx = pos.X + dir.X;
            int ny = pos.Y + dir.Y;
            return ny >= 0 && ny < Rows && nx >= 0 && nx < Cols && map[ny, nx] != 1;
        }

        private void PlayerTimer_Tick(object sender, EventArgs e)
        {
            if (gameOver) return;

            if (CanMove(player, nextDir))
            {
                currentDir = nextDir;
            }

            if (CanMove(player, currentDir))
            {
                player = new Point(player.X + currentDir.X, player.Y + currentDir.Y);

                if (map[player.Y, player.X] == 2)
                {
                    map[player.Y, player.X] = 0;
                    ballsCollected++;
                    score += 10;

                    // Grow snake tail slightly as more balls are collected
                    Point tail = snakeBody[snakeBody.Count - 1];
                    snakeBody.Add(tail);

                    PlayKidTone(784, 100);
                    SpawnNewBall();
                }
            }

            CheckGameOver();
            Invalidate();
        }

        private void SnakeTimer_Tick(object sender, EventArgs e)
        {
            if (gameOver) return;

            Point head = snakeBody[0];
            Point nextHead = GetNextStepBfs(head, player);

            if (nextHead != head)
            {
                for (int i = snakeBody.Count - 1; i > 0; i--)
                {
                    snakeBody[i] = snakeBody[i - 1];
                }
                snakeBody[0] = nextHead;
            }

            CheckGameOver();
            Invalidate();
        }

        private void CheckGameOver()
        {
            if (snakeBody.Contains(player))
            {
                gameOver = true;
                StopTimers();
                playAgainButton.Visible = true;
                playAgainButton.BringToFront();
                PlayKidTone(250, 220);
            }
        }

        private void PlayKidTone(int frequencyHz, int durationMs)
        {
            try
            {
                const int sampleRate = 22050;
                int samples = (int)(sampleRate * (durationMs / 1000.0));
                short[] wave = new short[samples];

                for (int i = 0; i < samples; i++)
                {
                    double t = (double)i / sampleRate;
                    double envelope = 1.0 - ((double)i / samples);
                    wave[i] = (short)(Math.Sin(2 * Math.PI * frequencyHz * t) * 8500 * envelope);
                }

                using (var ms = new MemoryStream())
                using (var bw = new BinaryWriter(ms))
                {
                    int dataSize = samples * 2;
                    bw.Write(new[] { 'R', 'I', 'F', 'F' });
                    bw.Write(36 + dataSize);
                    bw.Write(new[] { 'W', 'A', 'V', 'E' });
                    bw.Write(new[] { 'f', 'm', 't', ' ' });
                    bw.Write(16);
                    bw.Write((short)1);
                    bw.Write((short)1);
                    bw.Write(sampleRate);
                    bw.Write(sampleRate * 2);
                    bw.Write((short)2);
                    bw.Write((short)16);
                    bw.Write(new[] { 'd', 'a', 't', 'a' });
                    bw.Write(dataSize);

                    foreach (short s in wave)
                    {
                        bw.Write(s);
                    }

                    ms.Position = 0;
                    using (var playerSound = new SoundPlayer(ms))
                    {
                        playerSound.Play();
                    }
                }
            }
            catch
            {
            }
        }

        private Point GetNextStepBfs(Point start, Point target)
        {
            if (start == target) return start;

            bool[,] visited = new bool[Rows, Cols];
            Point[,] parent = new Point[Rows, Cols];
            Queue<Point> queue = new Queue<Point>();

            visited[start.Y, start.X] = true;
            queue.Enqueue(start);

            int[] dirsX = { 0, 0, -1, 1 };
            int[] dirsY = { -1, 1, 0, 0 };

            bool found = false;

            while (queue.Count > 0)
            {
                Point curr = queue.Dequeue();
                if (curr == target)
                {
                    found = true;
                    break;
                }

                for (int i = 0; i < 4; i++)
                {
                    int nx = curr.X + dirsX[i];
                    int ny = curr.Y + dirsY[i];

                    if (ny >= 0 && ny < Rows && nx >= 0 && nx < Cols &&
                        !visited[ny, nx] && map[ny, nx] != 1)
                    {
                        visited[ny, nx] = true;
                        parent[ny, nx] = curr;
                        queue.Enqueue(new Point(nx, ny));
                    }
                }
            }

            if (!found) return start;

            Point step = target;
            while (parent[step.Y, step.X] != start && parent[step.Y, step.X] != Point.Empty)
            {
                step = parent[step.Y, step.X];
            }

            return step;
        }

        private void Form1_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            using (var bgBrush = new SolidBrush(Color.FromArgb(18, 22, 30)))
            using (var hudBrush = new SolidBrush(Color.FromArgb(26, 32, 44)))
            {
                g.FillRectangle(bgBrush, ClientRectangle);
                g.FillRectangle(hudBrush, 0, 0, ClientSize.Width, HudHeight);
            }

            string hud = $"Score: {score}   |   Balls Collected: {ballsCollected}   |   Endless Mode   |   Controls: Arrows / WASD";
            using (Font hudFont = new Font("Segoe UI", 12, FontStyle.Bold))
            {
                g.DrawString(hud, hudFont, Brushes.White, new PointF(20, 15));
            }

            using (var floorBrush = new SolidBrush(Color.FromArgb(28, 34, 46)))
            using (var gridPen = new Pen(Color.FromArgb(42, 50, 66)))
            {
                for (int r = 0; r < Rows; r++)
                {
                    for (int c = 0; c < Cols; c++)
                    {
                        Rectangle rect = new Rectangle(
                            boardOffsetX + c * tileSize,
                            boardOffsetY + r * tileSize,
                            tileSize,
                            tileSize
                        );

                        if (map[r, c] == 1)
                            g.FillRectangle(Brushes.SlateGray, rect);
                        else
                            g.FillRectangle(floorBrush, rect);

                        g.DrawRectangle(gridPen, rect);

                        if (map[r, c] == 2)
                        {
                            int pad = Math.Max(5, tileSize / 5);
                            g.FillEllipse(Brushes.Gold, rect.X + pad, rect.Y + pad, tileSize - pad * 2, tileSize - pad * 2);
                        }
                    }
                }
            }

            DrawSnakeChaser(g);
            DrawChildPlayer(g);

            if (gameOver)
            {
                string title = $"Game Over! Final Score: {score} (Balls: {ballsCollected})";
                using (Font endFont = new Font("Segoe UI", 22, FontStyle.Bold))
                using (var overlayBrush = new SolidBrush(Color.FromArgb(205, 0, 0, 0)))
                {
                    g.FillRectangle(overlayBrush, ClientRectangle);
                    SizeF textSize = g.MeasureString(title, endFont);
                    float tx = (ClientSize.Width - textSize.Width) / 2;
                    float ty = (ClientSize.Height / 2) - 35;

                    g.DrawString(title, endFont, Brushes.OrangeRed, new PointF(tx, ty));
                }
            }
        }

        private void DrawChildPlayer(Graphics g)
        {
            int x = boardOffsetX + player.X * tileSize;
            int y = boardOffsetY + player.Y * tileSize;

            int bodyPadX = Math.Max(6, tileSize / 4);
            int bodyTop = y + (tileSize / 2);
            int bodyHeight = Math.Max(8, tileSize / 2 - 4);
            g.FillRectangle(Brushes.DodgerBlue, x + bodyPadX, bodyTop, tileSize - bodyPadX * 2, bodyHeight);

            int headSize = Math.Max(10, tileSize / 2 - 2);
            int headX = x + (tileSize - headSize) / 2;
            int headY = y + 3;
            g.FillEllipse(Brushes.PeachPuff, headX, headY, headSize, headSize);
            g.FillPie(Brushes.SaddleBrown, headX, headY - 1, headSize, headSize, 180, 180);

            int eyeSize = Math.Max(2, headSize / 5);
            g.FillEllipse(Brushes.Black, headX + headSize / 4, headY + headSize / 2, eyeSize, eyeSize);
            g.FillEllipse(Brushes.Black, headX + (headSize * 3) / 4 - eyeSize, headY + headSize / 2, eyeSize, eyeSize);
        }

        private void DrawSnakeChaser(Graphics g)
        {
            for (int i = snakeBody.Count - 1; i >= 1; i--)
            {
                Point seg = snakeBody[i];
                int sx = boardOffsetX + seg.X * tileSize;
                int sy = boardOffsetY + seg.Y * tileSize;
                int pad = Math.Max(5, tileSize / 5 + Math.Min(6, i));

                g.FillEllipse(Brushes.ForestGreen, sx + pad, sy + pad, tileSize - pad * 2, tileSize - pad * 2);
            }

            Point head = snakeBody[0];
            int hx = boardOffsetX + head.X * tileSize;
            int hy = boardOffsetY + head.Y * tileSize;
            int headPad = Math.Max(4, tileSize / 7);

            g.FillEllipse(Brushes.LimeGreen, hx + headPad, hy + headPad, tileSize - headPad * 2, tileSize - headPad * 2);

            int eyeSize = Math.Max(3, tileSize / 9);
            g.FillEllipse(Brushes.Red, hx + tileSize / 3 - eyeSize / 2, hy + tileSize / 3, eyeSize, eyeSize);
            g.FillEllipse(Brushes.Red, hx + (tileSize * 2) / 3 - eyeSize / 2, hy + tileSize / 3, eyeSize, eyeSize);
        }
    }
}