using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Reflection.Metadata.Ecma335;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Transactions;

namespace guscript
{
	public partial class Form1 : Form
	{
		public Form1()
		{
			InitializeComponent();
		}
		private void button1_Click(object sender, EventArgs e)
		{
			richTextBox1.Text = "";

			var lexer = new Lexer();

			var regions = lexer.Build(input_pole.Text);

			var parser = new Parser(regions);
			parser.Build();
			parser.Parse(0,out bool success);
			//if (!success) return;

			richTextBox1.AppendText(parser.about.ToString());
		}

	}
}
