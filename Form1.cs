using System.Diagnostics.CodeAnalysis;
using System.Reflection.Metadata.Ecma335;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Transactions;
using static guscript.Form1;

namespace guscript
{
	public partial class Form1 : Form
	{
		public enum VariableType { 
			num,
			str,
			any,
			function,
			nil
		}
		public enum TokenType { 
			number,
			str,

			nun,
			
			variable,
			variable_defining,
			function_defining,

			increment,
			decrement,
			addto,
			subto,
			condition,
			
			l_paren,
			r_paren,
			semicolon,
			
			call,

			op_define,
			op_add, op_sub, op_mul, op_div,

			open_f_brace, closed_f_brace,
			open_brace, closed_brace,
			arrow_right,
			arrow_left,

			comma,

			//function,

			bool_false,
			bool_true,
			eof
		}
		public struct Token { 
			public TokenType Type;
			public string cont;
		//	public int pos;
			public Token(TokenType t, string c /*int p*/) {
				Type = t;
				cont = c;
				//pos = p;
			}
		}
		public Dictionary<string, TokenType> tokenslist = new Dictionary<string, TokenType>
		{
			{ ";", TokenType.semicolon},
			{ ",", TokenType.comma},
			{ "+", TokenType.op_add},
			{ "-", TokenType.op_sub},
			{ "*", TokenType.op_mul},
			{ "/", TokenType.op_div},
			{ "=", TokenType.op_define},

			{ "++", TokenType.increment},
			{ "--", TokenType.decrement},
			{ "+=", TokenType.addto},
			{ "-=", TokenType.subto},

			{ "if", TokenType.condition },

			{ "local", TokenType.variable_defining },
			{ "function", TokenType.function_defining },

			{ "{", TokenType.open_f_brace},
			{ "}", TokenType.closed_f_brace},

			{ "(", TokenType.l_paren},
			{ ")", TokenType.r_paren},

			{ "false", TokenType.bool_false},
			{ "true", TokenType.bool_true},

			{ "->", TokenType.arrow_right},
			{ "<-", TokenType.arrow_left}
		};
		/*public Dictionary<string, (bool needs_args, VariableType[] eargs, Func<Variable[], Variable>)> built_in_functions = new Dictionary<string, (bool needs_args, VariableType[] eargs, Func<Variable[], Variable>)>
		{
			["line"] = new(true, new VariableType[] { VariableType.str }, (args) =>
			{
				about += $"\n{args[0].value}";
				return new(VariableType.nil, "");
			}),
		};*/
		//public List<Token> tokens = new List<Token>();
		public Form1()
		{
			InitializeComponent();
		}
		public static string about;
		//public enum NodeType { eof, num, variable, op, l_paren, r_paren }
		//public class Node
		//{
		//	public NodeType type { get; set; }
		//	public string value { get; set; }
		//	public int left { get; set; }
		//	public int right { get; set; }
		//	public Node(NodeType _type, string _value)
		//	{
		//		type = _type;
		//		value = _value;
		//	}
		//}
		public enum FunctionType { csfunction, guscriptfunction};
		public struct Variable { 
			public string value;
			public VariableType Type;
			public bool ReadOnly = false;
			public (
				FunctionType functiontype, 
				bool needs_args, VariableType[] expected_args, 
				Func<Variable[],Variable> func, 
				int region_link, VariableType returns) functioninfo;
			
			public Variable(VariableType type,string cont) { value = cont; Type = type; }
		}
		public Dictionary<string,Variable> variables = new Dictionary<string,Variable>();
		public void ErrorAnn(string str) {
			richTextBox1.Text += $"\n -- ERROR: {str}";
		}
		public void ConsoleLine(string str) { richTextBox1.Text += $"\n -- {str}"; }
		//public enum RegionState { if_statement}
		public class Region
		{
			public List<Token> tokens = new();
			public int Parent;
			public List<int> children = new();
			public List<int> local_variables = new();
			public Region(int _parent)
			{
				Parent = _parent;
			}
		}
		public List<Region> regions = new List<Region> { 
			new Region(-1)
		};
		//public static void RegionLex() { }
		public List<(string name, Variable variable)> built_in = new List<(string name, Variable variable)>()
		{
			//new("pi",new Variable{ ReadOnly = true, Type = VariableType.num, value = "3.1415"}),
			//new("a",new Variable{ ReadOnly = true, Type = VariableType.str, value = "guscript"}),
			new("line",new Variable{
				ReadOnly = true,
				Type = VariableType.function,
				functioninfo = new(
					FunctionType.csfunction, 
					true, 
					new VariableType[]{VariableType.any},
					(args) => {
						about += args[0].value;
						return new Variable(VariableType.nil,"");
					}, 0, VariableType.nil
				)
			}),
		};
		private void button1_Click(object sender, EventArgs e) 
		{
			richTextBox1.Text = "";

			variables.Clear();
			regions.Clear();

			foreach (var item in built_in)
			{
				variables.Add(item.name,item.variable);
			}

			current_token = 0;
			Tokens = RawLex(input_pole.Text);

			//regions = LexRegions(tokens.ToArray());
			RegionLex(0);
			Parse(0);

			richTextBox1.Text += $"\n{about}";
		}
		public List<Token> Tokens;
		public List<Token> RawLex(string str)
		{
			var tokens = new List<Token>();
		
			int cur = 0;
			string ss = "";

			for (int i = 0; i < str.Length; i++) {
				if (str[i] != '\n') ss += str[i];
			}
			str = ss;

			while (cur < str.Length) {

				if (char.IsWhiteSpace(str[cur])) { cur++; continue; }
				if (char.IsDigit(str[cur])) {
					int start = cur;
					var s = "";
					while (cur < str.Length && char.IsDigit(str[cur])) {
						s += str[cur];
						cur++;
					}
					tokens.Add(new Token(TokenType.number, s));
					continue;
				};
				bool m = false;
				var sorted = tokenslist.Keys.OrderByDescending(k => k.Length).ToList();

				foreach (var t in sorted)
				{
					if (str.Substring(cur).StartsWith(t))
					{
						tokens.Add(new Token(tokenslist[t], t));
						cur += t.Length;
						m = true;
					}
				}
				if (m) continue;
			
				//строки
				if (str[cur] == '"') {
					cur++;
					var s = "";
					while (cur < str.Length && str[cur] != '"')
					{
						s += str[cur];
						cur++;
					}
					tokens.Add(new Token(TokenType.str, s));
					cur++;
					continue;
				}

				if (char.IsLetter(str[cur])) {
					int start = cur;
					var s = "";
					while (cur < str.Length && char.IsLetter(str[cur])) {
						s += str[cur];
						cur++;
						
					}
					/*if (!variables.ContainsKey(s)) { 
						ErrorAnn($"Lexing Failed: unknown variable/method at position {cur} --> '{s}'");
						return tokens;
					}*/
					tokens.Add(new Token(TokenType.variable, s));
					continue;
				}
				

				//if (tokenslist.ContainsKey(str[cur].ToString())) { tokens.Add(new Token(tokenslist[str[cur].ToString()], str[cur].ToString(), cur)); cur++; continue; }
				ErrorAnn($"Lexing Failed: unknown symbol at position {cur} --> '{str[cur]}'");
				return tokens;
			}
			listBox1.Items.Clear();
			for(int i = 0; i < tokens.Count; i++) {
				Token token = tokens[i];
				string el = $"{i}. ({token.Type}) {token.cont}";
				listBox1.Items.Add(el);
			}
			ConsoleLine("Raw Lexed Succcesfuly");//*/
			return tokens;
		}

		public int current_token = 0;
		public int RegionLex(int parent)
		{
			Region region = new Region(parent);
			regions.Add(region);
			int r = regions.Count - 1;

			//List<int> children = new List<int>();
			while (current_token < Tokens.Count && Tokens[current_token].Type != TokenType.closed_f_brace)
			{
				if (Tokens[current_token].Type == TokenType.open_f_brace)
				{
					current_token++;

					region.children.Add(RegionLex(r));
				}
				else
				{
					region.tokens.Add(Tokens[current_token]);
					current_token++;

				}
				//current_token++;
			}
			if (current_token < Tokens.Count && Tokens[current_token].Type == TokenType.closed_f_brace) current_token++;
			return r;
		}
		/*public List<Variable> GetArgs(List<Token> tokens,ref int c, out bool res) { 
			/*var args = new List<Variable>();
			res = false;

			while (c < tokens.Count && tokens[c].Type != TokenType.closed_brace) {
				if (tokens[c].Type == TokenType.comma)
				{
					c++;
					continue;
				}

				if (tokens[c].Type == TokenType.variable)
				{
					if (variables.ContainsKey(tokens[c].cont))
					{
						args.Add(variables[tokens[c].cont]);
					}
					else
					{
						ErrorAnn($"Unknown variable (pos {c})");
						return args;
					}
				}
				else if (tokens[c].Type == TokenType.str) 
				{
					args.Add(new Variable(VariableType.str, tokens[c].cont));

				} else if (tokens[c].Type == TokenType.str) 
				{
					args.Add(new Variable(VariableType.num, tokens[c].cont));
				}
				else
				{
					ErrorAnn($"Unable to resolve variable type (pos {c}) --> '{tokens[c].cont}'");
					return args;
				}
				c++;
			}
			c++;
			res = true;
			return args;
		}*/
		public Variable Get(int region, ref int c, out bool m)
		{
			m = false;
			var r = regions[region];
			var tokens = r.tokens;

			var nil = new Variable(VariableType.nil, "");

			if (tokens[c].Type == TokenType.str)
			{
				m = true;
				var u = new Variable(VariableType.str, tokens[c].cont);
				c++;
				return u;
			} else if (tokens[c].Type == TokenType.number)
			{
				m = true;
				var u = new Variable(VariableType.num, tokens[c].cont);
				c++;
				return u;
			}
			else if (tokens[c].Type == TokenType.variable)
			{
				if (variables.ContainsKey(tokens[c].cont))
				{
					var u = variables[tokens[c].cont];
					c++;
					return u;
				} else
				{
					ErrorAnn($"Unknown variable (pos {c})");
					c++;
					return nil;
				}
			}

			ErrorAnn($"Unable to resolve variable type (pos {c}) --> '{tokens[c].cont}'");
			c++;
			return nil;
		}
		public void Parse(int region) {
			bool parsing = true;
			int c = 0;
			var r = regions[region];
			var tokens = r.tokens;
			bool Expect(TokenType exptype)
			{
				if (c + 1 < tokens.Count &&
					tokens[c + 1].Type != exptype)
				{
					ErrorAnn($"expected '{exptype}' at position '{c}'.");
					ConsoleLine("stopped parsing");
					return false;
				}
				c++;
				return true;
			}
			//List<Node> nodes = new List<Node>();
			while (c < tokens.Count && parsing) {
				Token startToken = tokens[c];
				switch (startToken.Type)
				{
					case TokenType.semicolon:
						c++;
						break;
					case TokenType.variable_defining:
						if (!Expect(TokenType.variable)) return;

						var varname = tokens[c].cont;

						if (!Expect(TokenType.op_define)) return;

						c++;

						var s = Get(region,ref c,out bool m);
						if (!m) return;

						if (!variables.ContainsKey(varname))
						{
							variables.Add(varname, s);
							r.local_variables.Add(variables.Count - 1);
						}
						else
						{
							ErrorAnn($"Variable '{varname}' is already declared (pos {c})");
						}

						//if (currenttoken + 1 >= tokens.Count) variables.Add(varname, new Variable(tokens[currenttoken + 1].cont));
						//c++;
						/*var type = (tokens[c].Type) switch
						{
							TokenType.number => VariableType.num,
							TokenType.str	 => VariableType.str,

							_ => VariableType.nil,

						};
						if (type != VariableType.nil) {
							if (!variables.ContainsKey(varname))
							{
								variables.Add(varname, new Variable(type, tokens[c].cont));
							} else
							{
								ErrorAnn($"Variable '{varname}' is already declared (pos {c})");
							}
							r.local_variables.Add(variables.Count - 1);
						}
						else
						{
							ErrorAnn($"Unable to resolve variable type (pos {c}) --> '{tokens[c].cont}'");
							return;
						}
						*/
						//c++;

						break;
					case TokenType.variable:
						
						if (variables.ContainsKey(tokens[c].cont))
						{
							var v = tokens[c].cont;
							c++;

							if (c >= tokens.Count)
							{
								ErrorAnn($"Unexpected <END OF FILE> (pos {c - 1})");
								return;
							}
							
							switch (tokens[c].Type)
							{
								case TokenType.l_paren:
									if (variables[v].Type != VariableType.function) {
										ErrorAnn($"Variable '{v}' is not a function");
										return;
									}
									//var args = GetArgs(tokens, ref c, out bool m);
									//if (!m) { return; };

									ConsoleLine("test");


									break;

								case TokenType.increment:
									if (variables[v].Type == VariableType.num)
									{
										var u = variables[v];
										u.value = (int.Parse(variables[v].value) + 1).ToString();
										variables[v] = u;
										c++;
									} else
									{
										ErrorAnn($"Variable '{v}' is not a number (pos {c - 1})");
										return;
									}
									break;
								case TokenType.decrement:
									if (variables[v].Type == VariableType.num)
									{
										var u = variables[v];
										u.value = (int.Parse(variables[v].value) - 1).ToString();
										variables[v] = u;
										c++;
									}
									else
									{
										ErrorAnn($"Variable '{v}' is not a number (pos {c - 1})");
										return;
									}
									break;

								case TokenType.addto:
									if (!variables[v].ReadOnly)
									{
										if (variables[v].Type == VariableType.num)
										{
											var right = Get(region,ref c,out bool l);
											if (!l) return;
											if (right.Type == VariableType.num)
											{
												var u = variables[v];
												u.value = (int.Parse(variables[v].value) + int.Parse(right.value)).ToString();
												variables[v] = u;
												c++;
											}
											else
											{
												ErrorAnn($"Identifier '{right.value}' is not a number (pos {c + 1})");
												return;
											}
											c++;
										}
										else if (variables[v].Type == VariableType.str)
										{
											if (tokens[c + 1].Type == TokenType.str)
											{
												var u = variables[v];
												u.value = variables[v].value + tokens[c + 1].cont;
												variables[v] = u;
												c++;
											}
											else
											{
												ErrorAnn($"Identifier '{tokens[c + 1].cont}' is not a string (pos {c + 1})");
												return;
											}
											c++;
										}
										else
										{
											ErrorAnn($"Variable '{v}' is not a number (pos {c - 1})");
											return;
										}
									}
									else {
										ErrorAnn($"Variable '{v}' is read only (pos {c})");
										return;
									}

									break;
								case TokenType.subto:
									if (variables[v].Type == VariableType.num)
									{
										if (tokens[c + 1].Type == TokenType.number)
										{
											var u = variables[v];
											u.value = (int.Parse(variables[v].value) - int.Parse(tokens[c + 1].cont)).ToString();
											variables[v] = u;
											c++;
										}
										else
										{
											ErrorAnn($"Identifier '{tokens[c + 1].cont}' is not a number (pos {c + 1})");
											return;
										}
										c++;
									}
									else
									{
										ErrorAnn($"Variable '{v}' is not a number (pos {c - 1})");
										return;
									}

									break;

								case TokenType.op_define:
									c++;



									break;
								default:
									ErrorAnn($"Expected Identifier (pos {c})");
									return;
									
							}
						} else
						{
							ErrorAnn($"Unknown variable (pos {c})");
							return;
						}

						break;
					default:
						ErrorAnn($"Unexpected '{tokens[c].cont}' (pos {c})");
						parsing = false;
						break;
				}
			}
		}
	}
}
