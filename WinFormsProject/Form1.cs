using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace NeuralLineClassifier
{
    public partial class MainForm : Form
    {
        // Constants for UI layout and neural network parameters
        private const int GraphSize = 500;
        private new const int Margin = 40;
        private const int EpochsPerTrain = 10;
        private const double LearningRate = 0.1;

        // UI controls
        private Panel graphPanel;
        private TextBox slopeBox;
        private Button drawLineButton, trainButton, classifyButton, resetButton, clearPointsButton;
        private Label statusLabel;

        // UI for epochs
        private Label adaptiveEpochLabel;
        private Label fixedEpochLabel;
        private CheckBox adaptiveCheckBox;
        private TextBox fixedEpochBox;
        private Label fixedEpochInputLabel;
        private Label fixedEpochHelpLabel;

        // Data for points and labels
        private List<PointF> points = new();
        private List<int> labels = new();
        private double slope = 1.0; // Current slope for the separating line
        private NeuralNetwork network = new(2, 6, 1, LearningRate); // Neural network instance
        private int adaptiveEpochs = 10; // Starting value for adaptive training

        /// <summary>
        /// Initializes the form, UI controls, and event handlers.
        /// </summary>
        public MainForm()
        {
            Text = "Interactive Neural Network Line Classifier";
            ClientSize = new Size(800, 600);

            // Graph panel for drawing points and the line
            graphPanel = new Panel
            {
                Location = new Point(Margin, Margin),
                Size = new Size(GraphSize, GraphSize),
                BackColor = Color.White
            };
            graphPanel.Paint += GraphPanel_Paint;
            graphPanel.MouseClick += GraphPanel_MouseClick;
            Controls.Add(graphPanel);

            // Slope input label and textbox
            Controls.Add(new Label
            {
                Text = "Slope (m):",
                Location = new Point(GraphSize + 2 * Margin, Margin + 10),
                AutoSize = true
            });
            slope = 1; // Ensure slope starts at 1
            slopeBox = new TextBox
            {
                Text = "1",
                Location = new Point(GraphSize + 2 * Margin + 70, Margin + 7),
                Width = 60
            };
            Controls.Add(slopeBox);

            // Fixed Epochs input label (above buttons)
            fixedEpochInputLabel = new Label
            {
                Text = "Fixed Epochs:",
                Location = new Point(GraphSize + 2 * Margin, Margin + 40),
                AutoSize = true
            };
            Controls.Add(fixedEpochInputLabel);

            // Fixed epoch input box (next to label)
            fixedEpochBox = new TextBox
            {
                Text = EpochsPerTrain.ToString(),
                Location = new Point(GraphSize + 2 * Margin + 90, Margin + 37),
                Width = 60
            };
            Controls.Add(fixedEpochBox);

            // Help label for fixed epochs (just below input)
            fixedEpochHelpLabel = new Label
            {
                Text = "Enter number of epochs for fixed training.",
                Location = new Point(GraphSize + 2 * Margin, Margin + 62),
                AutoSize = true,
                ForeColor = Color.Gray
            };
            Controls.Add(fixedEpochHelpLabel);

            // Draw line button (moved down)
            drawLineButton = new Button
            {
                Text = "Draw Line",
                Location = new Point(GraphSize + 2 * Margin, Margin + 90),
                Width = 130
            };
            // Draws the line with the slope from the input box
            drawLineButton.Click += (s, e) =>
            {
                if (double.TryParse(slopeBox.Text, out var m))
                {
                    slope = m;
                    graphPanel.Invalidate();
                }
                else
                {
                    MessageBox.Show("Slope must be a number (can be negative or decimal).");
                    slopeBox.Text = slope.ToString(); // Reset to last valid value
                }
            };
            Controls.Add(drawLineButton);

            // Train button (moved down)
            trainButton = new Button
            {
                Text = "Train and Run Network",
                Location = new Point(GraphSize + 2 * Margin, Margin + 130),
                Width = 130
            };
            trainButton.Click += Train_And_Run_Button_Click;
            Controls.Add(trainButton);

            // Classify button (moved down)
            classifyButton = new Button
            {
                Text = "Classify Points",
                Location = new Point(GraphSize + 2 * Margin, Margin + 170),
                Width = 130
            };
            // Redraws the panel to show current classifications
            classifyButton.Click += (s, e) =>
            {
                graphPanel.Invalidate();
            };
            Controls.Add(classifyButton);

            // Reset button (moved down)
            resetButton = new Button
            {
                Text = "Reset Network",
                Location = new Point(GraphSize + 2 * Margin, Margin + 210),
                Width = 130
            };
            // Resets the neural network to initial weights
            resetButton.Click += (s, e) =>
            {
                network = new NeuralNetwork(2, 6, 1, LearningRate);
                statusLabel.Text = "Network reset.";
                graphPanel.Invalidate();
            };
            Controls.Add(resetButton);

            // Clear points button (moved down)
            clearPointsButton = new Button
            {
                Text = "Clear Points",
                Location = new Point(GraphSize + 2 * Margin, Margin + 250),
                Width = 130
            };
            // Clears all user-added points and labels
            clearPointsButton.Click += (s, e) =>
            {
                points.Clear();
                labels.Clear();
                statusLabel.Text = "Points cleared.";
                graphPanel.Invalidate();
            };
            Controls.Add(clearPointsButton);

            // Adaptive training checkbox (moved down)
            adaptiveCheckBox = new CheckBox
            {
                Text = "Use Adaptive Training",
                Location = new Point(GraphSize + 2 * Margin, Margin + 290),
                AutoSize = true
            };
            // Toggles between adaptive and fixed training modes
            adaptiveCheckBox.CheckedChanged += (s, e) =>
            {
                UpdateEpochLabels();
            };
            Controls.Add(adaptiveCheckBox);

            // Status label (bottom left)
            statusLabel = new Label
            {
                Text = "Add points and set slope.",
                Location = new Point(Margin, GraphSize + Margin + 10),
                AutoSize = true
            };
            Controls.Add(statusLabel);

            // Adaptive/fixed epoch feedback labels (bottom left)
            adaptiveEpochLabel = new Label
            {
                Text = $"Adaptive Epochs: {adaptiveEpochs}",
                Location = new Point(Margin, GraphSize + Margin + 35),
                AutoSize = true,
                Visible = false
            };
            Controls.Add(adaptiveEpochLabel);

            fixedEpochLabel = new Label
            {
                Text = $"Epochs: {EpochsPerTrain}",
                Location = new Point(Margin, GraphSize + Margin + 35),
                AutoSize = true,
                Visible = true
            };
            Controls.Add(fixedEpochLabel);

            // Set initial visibility of epoch controls
            UpdateEpochLabels();
        }

        /// <summary>
        /// Updates the visibility and text of epoch-related UI elements based on training mode.
        /// </summary>
        private void UpdateEpochLabels()
        {
            if (adaptiveCheckBox.Checked)
            {
                adaptiveEpochLabel.Visible = true;
                adaptiveEpochLabel.Text = $"Adaptive Epochs: {adaptiveEpochs}";
                fixedEpochLabel.Visible = false;
                fixedEpochInputLabel.Visible = false;
                fixedEpochBox.Visible = false;
                fixedEpochHelpLabel.Visible = false;
            }
            else
            {
                adaptiveEpochLabel.Visible = false;
                fixedEpochLabel.Visible = true;
                fixedEpochLabel.Text = $"Epochs: {GetFixedEpochs()}";
                fixedEpochInputLabel.Visible = true;
                fixedEpochBox.Visible = true;
                fixedEpochHelpLabel.Visible = true;
            }
        }

        /// <summary>
        /// Handles mouse clicks on the graph panel to add new points and assign labels.
        /// </summary>
        private void GraphPanel_MouseClick(object sender, MouseEventArgs e)
        {
            // Map pixel to [0,1] coordinates
            float x = (float)(e.X) / (GraphSize - 1);
            float y = 1f - (float)(e.Y) / (GraphSize - 1);
            points.Add(new PointF(x, y));
            labels.Add(y > slope * x ? 1 : 0);
            graphPanel.Invalidate();
        }

        /// <summary>
        /// Handles drawing the grid, separating line, and points on the graph panel.
        /// </summary>
        private void GraphPanel_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Color.White);

            // Draw grid
            using var gridPen = new Pen(Color.LightGray, 1);
            for (int i = 0; i <= 10; i++)
            {
                int px = i * (GraphSize - 1) / 10;
                g.DrawLine(gridPen, px, 0, px, GraphSize - 1);
                g.DrawLine(gridPen, 0, px, GraphSize - 1, px);
            }

            // Draw line y = m*x, clipped to [0,1]x[0,1]
            using var linePen = new Pen(Color.Blue, 2);

            List<PointF> intersections = new();

            // Intersect with left (x=0): y = 0
            float x = 0;
            float y = 0;
            if (y >= 0 && y <= 1)
                intersections.Add(new PointF(x, y));

            // Intersect with right (x=1): y = slope * 1
            x = 1;
            y = (float)(slope * x);
            if (y >= 0 && y <= 1)
                intersections.Add(new PointF(x, y));

            // Intersect with bottom (y=0): x = 0
            y = 0;
            if (slope != 0)
            {
                x = 0 / (float)slope; // always 0
                if (x >= 0 && x <= 1 && !intersections.Any(p => Math.Abs(p.X - x) < 1e-6 && Math.Abs(p.Y) < 1e-6))
                    intersections.Add(new PointF(x, y));
            }

            // Intersect with top (y=1): x = 1/slope
            y = 1;
            if (slope != 0)
            {
                x = 1f / (float)slope;
                if (x >= 0 && x <= 1 && !intersections.Any(p => Math.Abs(p.X - x) < 1e-6 && Math.Abs(p.Y - 1) < 1e-6))
                    intersections.Add(new PointF(x, y));
            }

            // Remove duplicates and keep only two points
            intersections = intersections
                .GroupBy(p => new { X = Math.Round(p.X, 6), Y = Math.Round(p.Y, 6) })
                .Select(gp => gp.First())
                .ToList();

            if (intersections.Count >= 2)
            {
                var p0 = ToPixel(intersections[0].X, intersections[0].Y);
                var p1 = ToPixel(intersections[1].X, intersections[1].Y);
                g.DrawLine(linePen, p0, p1);
            }

            // Draw points, colored by label and classification result
            for (int i = 0; i < points.Count; i++)
            {
                var pt = points[i];
                int label = labels[i];
                double output = network.FeedForward(new[] { (double)pt.X, (double)pt.Y })[0];
                bool classified = output > 0.5;
                Color color = label == 1
                    ? (classified ? Color.Green : Color.Orange)
                    : (classified ? Color.Red : Color.Gray);

                using var brush = new SolidBrush(color);
                var pixel = ToPixel(pt.X, pt.Y);
                g.FillEllipse(brush, pixel.X - 6, pixel.Y - 6, 12, 12);
            }
        }

        /// <summary>
        /// Converts normalized [0,1] coordinates to pixel coordinates for the graph panel.
        /// </summary>
        private Point ToPixel(float x, float y)
        {
            int px = (int)(x * (GraphSize - 1));
            int py = (int)((1f - y) * (GraphSize - 1));
            return new Point(px, py);
        }

        /// <summary>
        /// Handles the "Train and Run Network" button click, using either adaptive or fixed training.
        /// </summary>
        private void Train_And_Run_Button_Click(object sender, EventArgs e)
        {
            if (adaptiveCheckBox.Checked)
                AdaptiveTrainAndRun();
            else
                FixedTrainAndRun();
            UpdateEpochLabels();
        }

        /// <summary>
        /// Trains the network for a user-specified number of epochs (fixed mode).
        /// </summary>
        private void FixedTrainAndRun()
        {
            if (points.Count == 0)
            {
                statusLabel.Text = "Add points to train.";
                return;
            }

            int epochs = GetFixedEpochs();

            var inputs = points.Select(p => new[] { (double)p.X, (double)p.Y }).ToArray();
            var targets = labels.Select(l => new[] { (double)l }).ToArray();

            double acc = 0;
            for (int epoch = 0; epoch < epochs; epoch++)
            {
                for (int i = 0; i < inputs.Length; i++)
                {
                    network.Train(inputs[i], targets[i]);
                }
                acc = Accuracy(inputs, targets);
            }
            statusLabel.Text = $"Epochs: {epochs}, Accuracy: {acc * 100:F1}%";
            fixedEpochLabel.Text = $"Epochs: {epochs}";
            graphPanel.Invalidate();

            if (points.Count == 0)
            {
                MessageBox.Show("No points to classify.");
                return;
            }

            var above = new List<string>();
            var below = new List<string>();

            for (int i = 0; i < points.Count; i++)
            {
                var pt = points[i];
                // y > slope * x means above the line
                if (pt.Y > slope * pt.X)
                    above.Add($"({pt.X:F2}, {pt.Y:F2})");
                else
                    below.Add($"({pt.X:F2}, {pt.Y:F2})");
            }

            string msg = $"Points above the line:\n{string.Join(", ", above)}\n\nPoints below the line:\n{string.Join(", ", below)}";
            MessageBox.Show(msg, "Point Classification");
        }

        /// <summary>
        /// Trains the network for an increasing number of epochs if accuracy is not perfect (adaptive mode).
        /// </summary>
        private void AdaptiveTrainAndRun()
        {
            if (points.Count == 0)
            {
                statusLabel.Text = "Add points to train.";
                return;
            }

            var inputs = points.Select(p => new[] { (double)p.X, (double)p.Y }).ToArray();
            var targets = labels.Select(l => new[] { (double)l }).ToArray();

            int step = 10;
            double acc = 0;
            int totalEpochs = 0;

            for (int epoch = 0; epoch < adaptiveEpochs; epoch++)
            {
                for (int i = 0; i < inputs.Length; i++)
                    network.Train(inputs[i], targets[i]);
            }
            totalEpochs = adaptiveEpochs;
            acc = Accuracy(inputs, targets);

            if (acc < 1.0)
            {
                adaptiveEpochs += step; // Increase for next run
            }

            statusLabel.Text = $"Epochs: {totalEpochs}, Accuracy: {acc * 100:F1}%";
            adaptiveEpochLabel.Text = $"Adaptive Epochs: {adaptiveEpochs}";
            graphPanel.Invalidate();
        }

        /// <summary>
        /// Calculates the accuracy of the network on the given inputs and targets.
        /// </summary>
        private double Accuracy(double[][] inputs, double[][] targets)
        {
            int correct = 0;
            for (int i = 0; i < inputs.Length; i++)
            {
                double output = network.FeedForward(inputs[i])[0];
                int pred = output > 0.5 ? 1 : 0;
                if (pred == (int)targets[i][0]) correct++;
            }
            return (double)correct / inputs.Length;
        }

        /// <summary>
        /// Gets the user-specified number of epochs for fixed training, or the default if invalid.
        /// </summary>
        private int GetFixedEpochs()
        {
            if (int.TryParse(fixedEpochBox.Text, out int val) && val > 0)
                return val;
            return EpochsPerTrain;
        }

        /// <summary>
        /// Sets the slope from a string (used for testing and UI).
        /// </summary>
        public void SetSlopeFromText(string text)
        {
            slopeBox.Text = text;
            if (double.TryParse(slopeBox.Text, out var m))
            {
                slope = m;
                graphPanel.Invalidate();
            }
            else
            {
                // Optionally handle invalid input if needed
            }
        }

        /// <summary>
        /// Clears all points and labels (used for testing and UI).
        /// </summary>
        public void ClearPointsPublic()
        {
            points.Clear();
            labels.Clear();
            statusLabel.Text = "Points cleared.";
            graphPanel.Invalidate();
        }
    }

    /// <summary>
    /// Simple feedforward neural network with 1 hidden layer.
    /// </summary>
    public class NeuralNetwork
    {
        private readonly int inputSize, hiddenSize, outputSize;
        private readonly double[,] w1; // input -> hidden
        private readonly double[] b1;
        private readonly double[,] w2; // hidden -> output
        private readonly double[] b2;
        private readonly double lr;
        private readonly Random rnd = new();

        /// <summary>
        /// Initializes the neural network with random weights.
        /// </summary>
        public NeuralNetwork(int input, int hidden, int output, double learningRate)
        {
            inputSize = input;
            hiddenSize = hidden;
            outputSize = output;
            w1 = new double[input, hidden];
            b1 = new double[hidden];
            w2 = new double[hidden, output];
            b2 = new double[output];
            lr = learningRate;
            InitWeights();
        }

        /// <summary>
        /// Initializes weights and biases randomly.
        /// </summary>
        private void InitWeights()
        {
            for (int i = 0; i < inputSize; i++)
                for (int j = 0; j < hiddenSize; j++)
                    w1[i, j] = (rnd.NextDouble() - 0.5) * 2 * 0.5;
            for (int j = 0; j < hiddenSize; j++)
                b1[j] = 0;
            for (int j = 0; j < hiddenSize; j++)
                for (int k = 0; k < outputSize; k++)
                    w2[j, k] = (rnd.NextDouble() - 0.5) * 2 * 0.5;
            for (int k = 0; k < outputSize; k++)
                b2[k] = 0;
        }

        /// <summary>
        /// Performs a forward pass through the network.
        /// </summary>
        public double[] FeedForward(double[] input)
        {
            double[] h = new double[hiddenSize];
            for (int j = 0; j < hiddenSize; j++)
            {
                double sum = b1[j];
                for (int i = 0; i < inputSize; i++)
                    sum += input[i] * w1[i, j];
                h[j] = Sigmoid(sum);
            }
            double[] o = new double[outputSize];
            for (int k = 0; k < outputSize; k++)
            {
                double sum = b2[k];
                for (int j = 0; j < hiddenSize; j++)
                    sum += h[j] * w2[j, k];
                o[k] = Sigmoid(sum);
            }
            return o;
        }

        /// <summary>
        /// Trains the network on a single input/target pair using backpropagation.
        /// </summary>
        public void Train(double[] input, double[] target)
        {
            // Forward pass
            double[] h = new double[hiddenSize];
            double[] hRaw = new double[hiddenSize];
            for (int j = 0; j < hiddenSize; j++)
            {
                double sum = b1[j];
                for (int i = 0; i < inputSize; i++)
                    sum += input[i] * w1[i, j];
                hRaw[j] = sum;
                h[j] = Sigmoid(sum);
            }
            double[] o = new double[outputSize];
            double[] oRaw = new double[outputSize];
            for (int k = 0; k < outputSize; k++)
            {
                double sum = b2[k];
                for (int j = 0; j < hiddenSize; j++)
                    sum += h[j] * w2[j, k];
                oRaw[k] = sum;
                o[k] = Sigmoid(sum);
            }

            // Backward pass (backpropagation)
            double[] dOut = new double[outputSize];
            for (int k = 0; k < outputSize; k++)
                dOut[k] = (o[k] - target[k]) * SigmoidDeriv(oRaw[k]);

            double[] dHidden = new double[hiddenSize];
            for (int j = 0; j < hiddenSize; j++)
            {
                double sum = 0;
                for (int k = 0; k < outputSize; k++)
                    sum += dOut[k] * w2[j, k];
                dHidden[j] = sum * SigmoidDeriv(hRaw[j]);
            }

            // Update weights and biases using gradient descent
            for (int j = 0; j < hiddenSize; j++)
                for (int k = 0; k < outputSize; k++)
                    w2[j, k] -= lr * dOut[k] * h[j];
            for (int k = 0; k < outputSize; k++)
                b2[k] -= lr * dOut[k];

            for (int i = 0; i < inputSize; i++)
                for (int j = 0; j < hiddenSize; j++)
                    w1[i, j] -= lr * dHidden[j] * input[i];
            for (int j = 0; j < hiddenSize; j++)
                b1[j] -= lr * dHidden[j];
        }

        /// <summary>
        /// Sigmoid activation function.
        /// </summary>
        private static double Sigmoid(double x) => 1.0 / (1.0 + Math.Exp(-x));

        /// <summary>
        /// Derivative of the sigmoid function, used for backpropagation.
        /// </summary>
        private static double SigmoidDeriv(double x)
        {
            double s = Sigmoid(x);
            return s * (1 - s);
        }
    }
}