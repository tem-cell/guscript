namespace guscript
{
	partial class Form1
	{
		/// <summary>
		///  Required designer variable.
		/// </summary>
		private System.ComponentModel.IContainer components = null;

		/// <summary>
		///  Clean up any resources being used.
		/// </summary>
		/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
		protected override void Dispose(bool disposing)
		{
			if (disposing && (components != null))
			{
				components.Dispose();
			}
			base.Dispose(disposing);
		}

		#region Windows Form Designer generated code

		/// <summary>
		///  Required method for Designer support - do not modify
		///  the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			input_pole = new RichTextBox();
			button1 = new Button();
			richTextBox1 = new RichTextBox();
			richTextBox2 = new RichTextBox();
			label1 = new Label();
			SuspendLayout();
			// 
			// input_pole
			// 
			input_pole.Location = new Point(24, 22);
			input_pole.Name = "input_pole";
			input_pole.Size = new Size(552, 337);
			input_pole.TabIndex = 0;
			input_pole.Text = "";
			// 
			// button1
			// 
			button1.Location = new Point(25, 365);
			button1.Name = "button1";
			button1.Size = new Size(112, 34);
			button1.TabIndex = 1;
			button1.Text = "Parse";
			button1.UseVisualStyleBackColor = true;
			button1.Click += button1_Click;
			// 
			// richTextBox1
			// 
			richTextBox1.Location = new Point(25, 405);
			richTextBox1.Name = "richTextBox1";
			richTextBox1.ReadOnly = true;
			richTextBox1.Size = new Size(551, 159);
			richTextBox1.TabIndex = 2;
			richTextBox1.Text = "";
			// 
			// richTextBox2
			// 
			richTextBox2.Location = new Point(582, 22);
			richTextBox2.Name = "richTextBox2";
			richTextBox2.Size = new Size(405, 454);
			richTextBox2.TabIndex = 3;
			richTextBox2.Text = "";
			// 
			// label1
			// 
			label1.AutoSize = true;
			label1.Location = new Point(914, 479);
			label1.Name = "label1";
			label1.Size = new Size(73, 25);
			label1.TabIndex = 4;
			label1.Text = "console";
			// 
			// Form1
			// 
			AutoScaleDimensions = new SizeF(10F, 25F);
			AutoScaleMode = AutoScaleMode.Font;
			ClientSize = new Size(999, 576);
			Controls.Add(label1);
			Controls.Add(richTextBox2);
			Controls.Add(richTextBox1);
			Controls.Add(button1);
			Controls.Add(input_pole);
			Name = "Form1";
			Text = "Form1";
			ResumeLayout(false);
			PerformLayout();
		}

		#endregion

		private RichTextBox input_pole;
		private Button button1;
		private RichTextBox richTextBox1;
		private RichTextBox richTextBox2;
		private Label label1;
	}
}
