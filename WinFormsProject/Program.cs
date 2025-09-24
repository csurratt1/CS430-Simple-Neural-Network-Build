using System;
using System.Windows.Forms;
using NeuralLineClassifier; // Add this using if not present

namespace WinFormsProject
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}