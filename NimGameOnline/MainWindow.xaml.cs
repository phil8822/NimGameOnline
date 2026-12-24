using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NimGameOnline
{
    public partial class MainWindow : Window
    {
        private readonly NimGame game = new NimGame();

        public MainWindow()
        {
            InitializeComponent();
            DrawBoard();
        }

        private void DrawBoard()
        {
            int[] piles = game.Piles;

            DrawPile(Pile1Panel, piles[0], Brushes.SteelBlue);
            DrawPile(Pile2Panel, piles[1], Brushes.ForestGreen);
            DrawPile(Pile3Panel, piles[2], Brushes.DarkOrange);
        }

        private void DrawPile(
            StackPanel panel,
            int count,
            Brush color)
        {
            panel.Children.Clear();

            for (int i = 0; i < count; i++)
            {
                Rectangle rect = new Rectangle
                {
                    Width = 80,
                    Height = 25,
                    Fill = color,
                    Stroke = Brushes.Black,
                    StrokeThickness = 1,
                    Margin = new Thickness(2)
                };

                panel.Children.Add(rect);
            }
        }

        private void MoveButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (game.IsGameOver)
                return;

            int stack = StackSelector.SelectedIndex + 1;

            if (!int.TryParse(RemoveCount.Text, out int amount))
            {
                StatusText.Text = "Enter a valid number.";
                return;
            }

            if (!game.PlayerMove(stack, amount))
            {
                StatusText.Text = "Invalid move. Try again.";
                return;
            }

            DrawBoard();

            // In misère Nim, taking the last object loses.
            if (game.IsGameOver)
            {
                StatusText.Text =
                    "You took the last object. Computer wins!";

                MoveButton.IsEnabled = false;
                return;
            }

            // Computer's turn
            var move = game.ComputerMove();

            DrawBoard();

            if (game.IsGameOver)
            {
                StatusText.Text =
                    $"Computer removed {move.Amount} from stack " +
                    $"{move.Stack} and lost. You win!";

                MoveButton.IsEnabled = false;
                return;
            }

            StatusText.Text =
                $"Computer removed {move.Amount} from stack " +
                $"{move.Stack}. Your turn.";
        }

        private void NewGameButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            game.Restart();

            MoveButton.IsEnabled = true;

            StackSelector.SelectedIndex = 0;
            RemoveCount.Text = "1";

            StatusText.Text = "New game. Your turn.";

            DrawBoard();
        }
    }
}