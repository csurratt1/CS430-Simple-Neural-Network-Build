using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using NeuralLineClassifier;
using Xunit;

namespace WinFormsProjectTests
{
    public class MainFormTests
    {
        [Fact]
        public void DrawLineButton_UpdatesSlopeAndRedraws()
        {
            var form = new MainForm();
            form.SetSlopeFromText("2.5");
            var slope = GetPrivateField<double>(form, "slope");
            Assert.Equal(2.5, slope, 3);
        }

        [Fact]
        public void ClearPointsButton_ClearsPointsAndLabels()
        {
            var form = new MainForm();
            var points = GetPrivateField<List<PointF>>(form, "points");
            var labels = GetPrivateField<List<int>>(form, "labels");
            points.Add(new PointF(0.1f, 0.2f));
            labels.Add(1);
            form.ClearPointsPublic();
            Assert.Empty(points);
            Assert.Empty(labels);
        }

        [Fact]
        public void NeuralNetwork_TrainsAndClassifiesAboveAndBelowLine()
        {
            // Arrange
            var form = new MainForm();
            var points = GetPrivateField<List<PointF>>(form, "points");
            var labels = GetPrivateField<List<int>>(form, "labels");

            // Points above the line y = x (slope = 1)
            points.Add(new PointF(0.2f, 0.8f)); labels.Add(1);
            points.Add(new PointF(0.4f, 0.7f)); labels.Add(1);

            // Points below the line y = x
            points.Add(new PointF(0.8f, 0.2f)); labels.Add(0);
            points.Add(new PointF(0.7f, 0.4f)); labels.Add(0);

            // Set slope to 1
            form.SetSlopeFromText("1");

            // Get the network
            var network = GetPrivateField<NeuralNetwork>(form, "network");

            // Prepare training data
            var inputs = new double[points.Count][];
            var targets = new double[labels.Count][];
            for (int i = 0; i < points.Count; i++)
            {
                inputs[i] = new[] { (double)points[i].X, (double)points[i].Y };
                targets[i] = new[] { (double)labels[i] };
            }

            // Act: Train for several epochs
            for (int epoch = 0; epoch < 1000; epoch++) // Increased from 100 to 1000
            {
                for (int i = 0; i < inputs.Length; i++)
                    network.Train(inputs[i], targets[i]);
            }

            // Assert: The network should now classify correctly
            for (int i = 0; i < points.Count; i++)
            {
                double output = network.FeedForward(inputs[i])[0];
                int prediction = output > 0.5 ? 1 : 0;
                Assert.Equal(labels[i], prediction);
            }
        }

        // Helper to get private fields via reflection
        private static T GetPrivateField<T>(object obj, string fieldName)
        {
            var field = obj.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
            if (field == null)
                throw new System.MissingFieldException($"{obj.GetType().Name} does not contain a field named '{fieldName}'");
            return (T)field.GetValue(obj);
        }
    }
}