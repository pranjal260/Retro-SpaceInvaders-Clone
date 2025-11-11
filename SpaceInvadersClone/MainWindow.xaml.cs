using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Media;

namespace SpaceInvadersClone
{
    public partial class MainWindow : Window
    {
        DispatcherTimer gameTimer = new DispatcherTimer();
        DispatcherTimer blinkTimer = new DispatcherTimer();
        DispatcherTimer instructionsTimer = new DispatcherTimer();
        List<Image> enemies = new List<Image>();
        List<Rectangle> bullets = new List<Rectangle>();
        bool moveLeft, moveRight;
        int score = 0;
        MediaPlayer shootSound = new MediaPlayer();
        MediaPlayer explodeSound = new MediaPlayer();

        double enemyMoveDirection = 1;
        double enemySpeed = 1;
        bool isGameOver = false;
        bool isBlinkVisible = true;
        bool shouldDrop = false;
        private bool hasDroppedThisBounce = false;

        public MainWindow()
        {
            InitializeComponent();

            gameTimer.Interval = TimeSpan.FromMilliseconds(20);
            gameTimer.Tick += GameLoop;

            blinkTimer.Interval = TimeSpan.FromMilliseconds(500);
            blinkTimer.Tick += BlinkGameOver;

            instructionsTimer.Interval = TimeSpan.FromSeconds(3);
            instructionsTimer.Tick += (s, e) =>
            {
                //InstructionsText.Visibility = Visibility.Hidden;
                instructionsTimer.Stop();
            };

            shootSound.Open(new Uri("Sounds/shoot.wav", UriKind.Relative));
            explodeSound.Open(new Uri("Sounds/explosion.wav", UriKind.Relative));

            StartGame();
        }

        private void BlinkGameOver(object sender, EventArgs e)
        {
            if (!isGameOver)
            {
                blinkTimer.Stop();
                GameOverText.Visibility = Visibility.Hidden;
                return;
            }

            GameOverText.Visibility = isBlinkVisible ? Visibility.Visible : Visibility.Hidden;
            isBlinkVisible = !isBlinkVisible;
        }


        private void StartGame()
        {
            //GameOverPanel.Visibility = Visibility.Hidden;
            //InstructionsText.Visibility = Visibility.Visible;
            instructionsTimer.Start();
            score = 0;
            ScoreText.Text = $"Score: {score}";
            isGameOver = false;

            CreateEnemies();

            gameTimer.Start();
        }

        private void CreateEnemies()
        {
            enemies.Clear();
            GameCanvas.Children.Clear();
            GameCanvas.Children.Add(Player);
            GameCanvas.Children.Add(ScoreText);
            GameCanvas.Children.Add(GameOverText);
            GameCanvas.Children.Add(RestartInstructionText);

            //GameCanvas.Children.Add(GameOverPanel);
            //GameCanvas.Children.Add(InstructionsText);

            int rows = 3;
            int cols = 8;
            double startX = 80;
            double startY = 50;
            double spacingX = 60;
            double spacingY = 50;

            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    Image enemy = new Image
                    {
                        Width = 40,
                        Height = 40,
                        Source = new BitmapImage(new Uri($"Images/alien{(row % 3) + 1}.PNG", UriKind.Relative))
                    };
                    Canvas.SetLeft(enemy, startX + col * spacingX);
                    Canvas.SetTop(enemy, startY + row * spacingY);
                    GameCanvas.Children.Add(enemy);
                    enemies.Add(enemy);
                }
            }
        }

        private void GameLoop(object sender, EventArgs e)
        {
            if (isGameOver) return;

            double playerLeft = Canvas.GetLeft(Player);
            if (moveLeft && playerLeft > 0)
                Canvas.SetLeft(Player, playerLeft - 5);
            if (moveRight && playerLeft + Player.Width < GameCanvas.ActualWidth)
                Canvas.SetLeft(Player, playerLeft + 5);

            MoveBullets();
            MoveEnemies();
            CheckCollisions();
        }

        private void MoveBullets()
        {
            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                Rectangle bullet = bullets[i];
                double top = Canvas.GetTop(bullet);
                Canvas.SetTop(bullet, top - 15);

                if (top < 0)
                {
                    GameCanvas.Children.Remove(bullet);
                    bullets.RemoveAt(i);
                }
            }
        }

        private void MoveEnemies()
        {
            bool edgeHit = false;

            foreach (var enemy in enemies)
            {
                double left = Canvas.GetLeft(enemy);
                Canvas.SetLeft(enemy, left + enemyMoveDirection * enemySpeed);

                if (left + enemy.Width >= GameCanvas.ActualWidth - 5 || left <= 5)
                {
                    edgeHit = true;
                }
            }

            if (edgeHit && !hasDroppedThisBounce)
            {
                enemyMoveDirection *= -1;
                foreach (var enemy in enemies)
                {
                    double top = Canvas.GetTop(enemy);
                    Canvas.SetTop(enemy, top + 10);
                    if (top + enemy.Height >= Canvas.GetTop(Player))
                    {
                        GameOver();
                    }
                }
                hasDroppedThisBounce = true;
            }
            else if (!edgeHit)
            {
                hasDroppedThisBounce = false;
            }
        }

        private void CheckCollisions()
        {
            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                Rectangle bullet = bullets[i];
                Rect bulletHitBox = new Rect(Canvas.GetLeft(bullet), Canvas.GetTop(bullet), bullet.Width, bullet.Height);

                for (int j = enemies.Count - 1; j >= 0; j--)
                {
                    Image enemy = enemies[j];
                    Rect enemyHitBox = new Rect(Canvas.GetLeft(enemy), Canvas.GetTop(enemy), enemy.Width, enemy.Height);

                    if (bulletHitBox.IntersectsWith(enemyHitBox))
                    {
                        explodeSound.Position = TimeSpan.Zero;
                        explodeSound.Play();

                        GameCanvas.Children.Remove(enemy);
                        enemies.RemoveAt(j);

                        GameCanvas.Children.Remove(bullet);
                        bullets.RemoveAt(i);

                        score += 10;
                        ScoreText.Text = $"Score: {score}";

                        if (enemies.Count == 0)
                        {
                            GameOver();
                        }
                        return;
                    }
                }
            }
        }

        private void GameOver()
        {
            

            gameTimer.Stop();
            isGameOver = true;
            GameOverText.Visibility = Visibility.Visible;
            RestartInstructionText.Visibility = Visibility.Visible;
            blinkTimer.Start();
        }



        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Left || e.Key == Key.A)
                moveLeft = true;
            if (e.Key == Key.Right || e.Key == Key.D)
                moveRight = true;
            if (e.Key == Key.Space)
                Shoot();
            if (e.Key == Key.R && isGameOver)
            {
                blinkTimer.Stop();
                isBlinkVisible = true;
                RestartGame();
            }
        }

        private void Window_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Left || e.Key == Key.A)
                moveLeft = false;
            if (e.Key == Key.Right || e.Key == Key.D)
                moveRight = false;
        }

        private void Shoot()
        {
            //if (bullets.Count < 1)
            //{
                Rectangle bullet = new Rectangle
                {
                    Width = 5,
                    Height = 20,
                    Fill = Brushes.Yellow
                };

                double playerLeft = Canvas.GetLeft(Player);
                double playerTop = Canvas.GetTop(Player);

                // Center bullet above the Polygon spaceship (width ~50)
                double bulletLeft = playerLeft + 25 - bullet.Width / 2;
                double bulletTop = playerTop - bullet.Height;

                Canvas.SetLeft(bullet, bulletLeft);
                Canvas.SetTop(bullet, bulletTop);

                GameCanvas.Children.Add(bullet);
                bullets.Add(bullet);

                shootSound.Position = TimeSpan.Zero;
                shootSound.Play();
            //}
        }



        private void RestartGame()
        {
            GameOverText.Visibility = Visibility.Hidden;
            RestartInstructionText.Visibility = Visibility.Hidden;
            foreach (var bullet in bullets)
                GameCanvas.Children.Remove(bullet);
            bullets.Clear();

            foreach (var enemy in enemies)
                GameCanvas.Children.Remove(enemy);
            enemies.Clear();

            Canvas.SetLeft(Player, 375);
            Canvas.SetTop(Player, 530);
             // ✅ Hide Game Over on restart


            StartGame();
        }
    }
}
