using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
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
			op,

			l_brace, r_brace,
			arrow_right,
			arrow_left,

			comma,

			//function,

			retuurn,

			bool_false,
			bool_true,
			eof
		}
		public struct Token { 
			public TokenType Type;
			public string cont;
			public int pos;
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
			{ "+", TokenType.op},
			{ "-", TokenType.op},
			{ "*", TokenType.op},
			{ "/", TokenType.op},
			{ "=", TokenType.op_define},

			{ "++", TokenType.increment},
			{ "--", TokenType.decrement},
			{ "+=", TokenType.addto},
			{ "-=", TokenType.subto},

			{ "if", TokenType.condition },
			{ "return", TokenType.retuurn },

			{ "local", TokenType.variable_defining },
			{ "const", TokenType.variable_defining },
			{ "function", TokenType.function_defining },

			{ "{", TokenType.l_brace},
			{ "}", TokenType.r_brace},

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
			//	bool needs_args, 
				string[] expected_args, 
				//string[] expected_g_args,
				Func<Dictionary<string,Variable>,Variable> func, 
				int region_link
				//VariableType returns
				) functioninfo;
			
			public Variable(VariableType type,string cont) { value = cont; Type = type; }
		}
		//public Dictionary<string,Variable> variables = new Dictionary<string,Variable>();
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
			public Dictionary<string, Variable> variables = new();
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
				//	true,
					new string[]{ "text"},
					//Array.Empty<string>(),
					(args) => {
						about += $"\n{args["text"].value}";
						return new Variable(VariableType.nil,"");
					}, 0// VariableType.nil
				){
				},
				value = "anon_csfunction__line"
			}),
			new("typeof",new Variable{
				ReadOnly = true,
				Type = VariableType.function,
				functioninfo = new(
					FunctionType.csfunction,
					//true,
					new string[]{ "var" },
					//Array.Empty<string>(),
					(args) => {
						//about += $"\n{args[0].value}";
						//return new Variable(VariableType.nil,"");
						return new Variable(VariableType.str,args["var"].Type switch {
							VariableType.num => "number",
							VariableType.str => "string",
							VariableType.function => "func",

							_ => "unknown"
						});
					}, 0 //VariableType.nil
				),
				value = "anon_csfunction__typeof"
			}),
		};
		private void button1_Click(object sender, EventArgs e) 
		{
			richTextBox1.Text = "";
			about = "";

			regions.Clear();
			
			Tokens = RawLex(input_pole.Text);
			current_token = 0;
			RegionLex(0);

			foreach (var item in built_in)
			{
				regions[0].variables.Add(item.name,item.variable);
			}

			
			

			//regions = LexRegions(tokens.ToArray());
			
			Parse(0,out bool h);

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
					while (cur < str.Length && char.IsDigit(str[cur]))
					{
						s += str[cur];
						cur++;
					}		
					tokens.Add(new Token(TokenType.number, s) { pos = cur});
					continue;
				};
				bool m = false;
				var sorted = tokenslist.Keys.OrderByDescending(k => k.Length).ToList();

				foreach (var t in sorted)
				{
					if (str.Substring(cur).StartsWith(t))
					{
						tokens.Add(new Token(tokenslist[t], t) { pos = cur});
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
					tokens.Add(new Token(TokenType.str, s) { pos = cur });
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
					tokens.Add(new Token(TokenType.variable, s) { pos = cur });
					continue;
				}
				

				//if (tokenslist.ContainsKey(str[cur].ToString())) { tokens.Add(new Token(tokenslist[str[cur].ToString()], str[cur].ToString(), cur)); cur++; continue; }
				ErrorAnn($"Lexing Failed: unknown symbol at position {tokens[cur].pos} --> '{tokens[str[cur]].pos}'");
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
			while (current_token < Tokens.Count && Tokens[current_token].Type != TokenType.r_brace)
			{
				if (Tokens[current_token].Type == TokenType.l_brace)
				{
					current_token++;

					var u = RegionLex(r);
					region.tokens.Add(new Token(TokenType.call,$"{u}"));

					region.children.Add(u);
				}
				else
				{
					region.tokens.Add(Tokens[current_token]);
					current_token++;

				}
				//current_token++;
			}
			if (current_token < Tokens.Count && Tokens[current_token].Type == TokenType.r_brace) current_token++;
			return r;
		}
		public Dictionary<string, Variable> GetArgs(int region, ref int c, Variable v, out bool m)
		{
			m = true;
			var r = regions[region];
			var tokens = r.tokens;

			var nil = new Variable(VariableType.nil, "");
			var args = new Dictionary<string,Variable>();
			c++;


			//var argg = new Dictionary<string, Variable>();
			//c++;
			for (var i = 0; i < v.functioninfo.expected_args.Length; i++)
			{
				if (tokens[c].Type == TokenType.comma) c++;
				var g = Get(region, ref c, out bool s);
				if (!s) return new() { [""] = nil };

				args.Add(v.functioninfo.expected_args[i], g);
			}

			return args;
		}
		public Variable Get(int region, ref int c, out bool m)
		{
			m = false;
			var r = regions[region];
			var tokens = r.tokens;
			var variables = r.variables;

			var nil = new Variable(VariableType.nil, "");

			Variable calc(ref int c, Variable v, out bool u, Token op) {
				u = false;
				c++;

				var ro = Get(region, ref c, out bool h);
				if (!h) return nil;

				if (v.Type == ro.Type)
				{
					var left = int.Parse(v.value);
					int right = int.Parse(ro.value);
					if (op.cont == "/" && right == 0)
					{
						ErrorAnn($"Unable to divide by zero (pos {c})");
						return nil;
					}

					var ret = new Variable(VariableType.num, (op.cont switch
					{
						"+" => left + right,
						"-" => left - right,
						"*" => left * right,
						"/" => left / right,

					}).ToString());
					//c++;
					u = true;
					return ret;
				}
				else
				{
					ErrorAnn($"Unable to convert '{ro.value}' ({get_type(ro)}) to {get_type(v)} (pos {c})");
					return nil;
				}
			}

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

				if (tokens[c].Type == TokenType.op)
				{
					var op = tokens[c];
					var s = calc(ref c, u, out bool y, op);
					if (!y) { return nil; }

					m = true;
					return s;
				}

				//c++;
				return u;
			}
			else if (tokens[c].Type == TokenType.l_paren)
			{
				c++;
				var left = Get(region, ref c, out bool ss);
				if (!ss) return nil;

				c++;

				if (tokens[c].Type == TokenType.op)
				{
					var op = tokens[c];
					var s = calc(ref c, left, out bool y, op);
					if (!y) { return nil; }

					m = true;
					return s;
				}
				//c++;
				m = true;
				return left;
			}
			else if (tokens[c].Type == TokenType.variable)
			{
				if (variables.ContainsKey(tokens[c].cont))
				{
					var v = variables[tokens[c].cont];
					if (v.Type == VariableType.function) {
						c++;
						if (tokens[c].Type!= TokenType.l_paren)
						{
							m = true;
							return v;
						}

						//if (!h) { return nil; }

						switch (v.functioninfo.functiontype)
						{
							case FunctionType.csfunction:
								{
									var args = GetArgs(region, ref c, v,out bool h);
									if (!h) { return nil; }

									if (args.Count > v.functioninfo.expected_args.Length)
									{
										ErrorAnn($"Provided too many args (pos {tokens[c].pos})");
										return nil;
									}
									else if (args.Count < v.functioninfo.expected_args.Length) {
										ErrorAnn($"Provided not enough args (pos {tokens[c].pos})");
										return nil;
									}
									var u = (v.functioninfo.func.Invoke(args));
									c++;
									m = true;
									return u;
								}
								//break;
							case FunctionType.guscriptfunction:
								{
									var args = GetArgs(region, ref c, v, out bool h);
									if (!h) { return nil; }

									if (args.Count > v.functioninfo.expected_args.Length)
									{
										ErrorAnn($"Provided too many args (pos {tokens[c].pos})");
										return nil;
									}
									else if (args.Count < v.functioninfo.expected_args.Length)
									{
										ErrorAnn($"Provided not enough args (pos {tokens[c].pos})");
										return nil;
									}

									foreach (var arg in args)
									{
										regions[v.functioninfo.region_link].variables.Add(arg.Key, arg.Value);
									}
									
									var u = Parse(v.functioninfo.region_link, out bool gg);
									if (!gg) return nil;

									regions[v.functioninfo.region_link].variables.Clear();

									c++;
									m = true;
									return u;
								}
								//break;
						}
						c++;

					} 
					else {
						var u = variables[tokens[c].cont];
						c++;

						if (tokens[c].Type == TokenType.op)
						{
							var op = tokens[c];
							var s = calc(ref c, v, out bool y, op);
							if (!y) { return nil; }

							m = true;
							return s;
						}

						m = true;
						return u;
					}
				
				} else
				{
					ErrorAnn($"Unknown variable (pos {tokens[c].pos})");
					c++;
					//m = true;
					return nil;
				}
			}

			ErrorAnn($"Unable to resolve variable type (pos {tokens[c].pos}) --> '{tokens[c].cont}'");
			c++;
			return nil;
		}
		public string get_type(Variable variable) => variable.Type switch
		{
			VariableType.num => "number",
			VariableType.str => "string",
			VariableType.function => "func",

			_ => "unknown"
		};
		public Variable Parse(int region,out bool m) {
			bool parsing = true;
			int c = 0;
			m = false;

			var r = regions[region];
			var tokens = r.tokens;
			var variables = r.variables;
			var nil = new Variable(VariableType.nil,"");

			bool Expect(TokenType exptype)
			{
				if (c + 1 < tokens.Count &&
					tokens[c + 1].Type != exptype)
				{
					ErrorAnn($"Expected '{exptype}' (pos {tokens[c + 1].pos})");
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
						switch (startToken.cont)
						{
							case "local":
								{ 
									if (!Expect(TokenType.variable)) return nil;

									var varname = tokens[c].cont;

									if (!Expect(TokenType.op_define)) return nil;		

									c++;

									var s = Get(region, ref c, out bool u);
									if (!u) return nil;

									if (!variables.ContainsKey(varname))
									{
										variables.Add(varname, s);
										//variables.Add(variables.Count - 1);
									}
									else
									{
										ErrorAnn($"Variable '{varname}' is already declared (pos {tokens[c].pos})");
										return nil;
									}
								}
								break;
							case "const":
								{
									if (!Expect(TokenType.variable)) return nil;

									var varname = tokens[c].cont;

									if (!Expect(TokenType.op_define)) return nil;

									c++;

									var s = Get(region, ref c, out bool u);
									s.ReadOnly = true;

									if (!u) return nil;

									if (!variables.ContainsKey(varname))
									{
										variables.Add(varname, s);
										//r.local_variables.Add(variables.Count - 1);
									}
									else
									{
										ErrorAnn($"Variable '{varname}' is already declared (pos {tokens[c].pos})");
									}
								}
								break;
						}
						break;
					case TokenType.variable:
						
						if (variables.ContainsKey(tokens[c].cont))
						{
							var v = tokens[c].cont;
							c++;

							if (c >= tokens.Count)
							{
								ErrorAnn($"Unexpected <END OF FILE> (pos {tokens[c - 1].pos})");
								return nil;
							}
							
							switch (tokens[c].Type)
							{
								case TokenType.l_paren:
									if (variables[v].Type != VariableType.function) {
										ErrorAnn($"Variable '{v}' is not a function");
										return nil;
									}
									//var args = GetArgs(tokens, ref c, out bool m);
									//if (!m) { return; };

									//c++;
									/*if (tokens[c].Type != TokenType.l_paren)
									{
										m = true;
										return v;
									}*/

									//if (!h) { return nil; }

									switch (variables[v].functioninfo.functiontype)
									{
										case FunctionType.csfunction:
											{
												var args = GetArgs(region, ref c, variables[v], out bool h);
												if (!h) { return nil; }

												if (args.Count > variables[v].functioninfo.expected_args.Length)
												{
													ErrorAnn($"Provided too many args (pos {tokens[c].pos})");
													return nil;
												}
												else if (args.Count < variables[v].functioninfo.expected_args.Length)
												{
													ErrorAnn($"Provided not enough args (pos {tokens[c].pos})");
													return nil;
												}
												variables[v].functioninfo.func.Invoke(args);
												c++;
												//m = true;
												//r eturn u;
											}
											break;
										case FunctionType.guscriptfunction:
											{
												var args = GetArgs(region, ref c, variables[v], out bool h);
												if (!h) { return nil; }

												if (args.Count > variables[v].functioninfo.expected_args.Length)
												{
													ErrorAnn($"Provided too many args (pos {tokens[c].pos})");
													return nil;
												}
												else if (args.Count < variables[v].functioninfo.expected_args.Length)
												{
													ErrorAnn($"Provided not enough args (pos {tokens[c].pos})");
													return nil;
												}
												foreach (var arg in args)
												{
													regions[variables[v].functioninfo.region_link].variables.Add(arg.Key,arg.Value);
												}
												Parse(variables[v].functioninfo.region_link, out bool gg);
												if (!gg) return nil;

												regions[variables[v].functioninfo.region_link].variables.Clear();

												c++;
												//m = true;
												//return u;
											}
											break;
									}
									c++;

									//ConsoleLine("test");


									break;

								case TokenType.increment:
									if (variables[v].ReadOnly) {
										ErrorAnn($"Variable '{v}' is read only (pos {tokens[c].pos})");
										return nil;
									}

									if (variables[v].Type == VariableType.num)
									{
										var a = variables[v];
										a.value = (int.Parse(variables[v].value) + 1).ToString();
										variables[v] = a;
										c++;
									} else
									{
										ErrorAnn($"Variable '{v}' is not a number (pos {tokens[c - 1].pos})");
										return nil;
									}
									break;
								case TokenType.decrement:
									if (variables[v].ReadOnly)
									{
										ErrorAnn($"Variable '{v}' is read only (pos {tokens[c].pos})");
										return nil;
									}

									if (variables[v].Type == VariableType.num)
									{
										var a = variables[v];
										a.value = (int.Parse(variables[v].value) - 1).ToString();
										variables[v] = a;
										c++;
									}
									else
									{
										ErrorAnn($"Variable '{v}' is not a number (pos {tokens[c - 1].pos})");
										return nil;
									}
									break;

								case TokenType.addto:
									if (variables[v].ReadOnly)
									{
										ErrorAnn($"Variable '{v}' is read only (pos {tokens[c].pos})");
										return nil;
									}

									if (variables[v].Type == VariableType.num)
										{
											c++;
											var right = Get(region,ref c,out bool l);
											if (!l) return nil;
											if (right.Type == VariableType.num)
											{
												var a = variables[v];
												a.value = (int.Parse(variables[v].value) + int.Parse(right.value)).ToString();
												variables[v] = a;
												//c++;
											}
											else
											{
												ErrorAnn($"Identifier '{right.value}' is not a number (pos {tokens[c + 1].pos})");
												return nil;
											}
											//c++;
										}
										else if (variables[v].Type == VariableType.str)
										{
											if (tokens[c + 1].Type == TokenType.str)
											{
												var a = variables[v];
												a.value = variables[v].value + tokens[c + 1].cont;
												variables[v] = a;
												c++;
											}
											else
											{
												ErrorAnn($"Identifier '{tokens[c + 1].cont}' is not a string (pos {tokens[c + 1].pos})");
												return nil;
											}
											c++;
										}
										else
										{
											ErrorAnn($"Variable '{v}' is not a number (pos {tokens[c - 1].pos})");
											return nil;
										}
									break;
								case TokenType.subto:
									{
										if (variables[v].ReadOnly)
										{
											ErrorAnn($"Variable '{v}' is read only (pos {tokens[c].pos})");
											return nil;
										}

										if (variables[v].Type == VariableType.num)
										{
											c++;
											var right = Get(region, ref c, out bool l);
											if (!l) return nil;
											if (right.Type == VariableType.num)
											{
												var a = variables[v];
												a.value = (int.Parse(variables[v].value) + int.Parse(right.value)).ToString();
												variables[v] = a;
												//c++;
											}
											else
											{
												ErrorAnn($"Identifier '{right.value}' is not a number (pos {tokens[c + 1].pos})");
												return nil;
											}
											//c++;
										}
										else
										{
											ErrorAnn($"Variable '{v}' is not a number (pos {tokens[c - 1].pos})");
											return nil;
										}
									}
									break;

								case TokenType.op_define:
									{
										c++;

										var right = Get(region, ref c, out bool h);
										//1.ToString();
										if (!h) return nil;

										if (variables[v].Type == right.Type)
										{
											variables[v] = right;
										} else
										{
											ErrorAnn($"Identifier {right.value} is not a {get_type(variables[v])}");
											return nil;
										}
									}
									break;
								default:
									ErrorAnn($"Expected Identifier (pos {tokens[c].pos})");
									return nil;
									
							}
						} else
						{
							ErrorAnn($"Unknown variable (pos {tokens[c].pos})");
							return nil;
						}

						break;
					case TokenType.retuurn:
						{
							c++;

							var ret = Get(region,ref c,out bool u);
							if (!u) return nil;
							
							m = true;
							return ret;
						}

					case TokenType.function_defining:
						{
							if (!Expect(TokenType.variable)) return nil;
							string funcname = tokens[c].cont;
							if (!Expect(TokenType.l_paren)) return nil;
							c++;

							Variable func = new Variable();
							List<string> args = new();
							while (c < tokens.Count && tokens[c].Type != TokenType.r_paren)
							{
								if (tokens[c].Type == TokenType.comma)
								{
									c++;
									continue;
								}
								args.Add(tokens[c].cont);
								c++;
							}
							func.Type = VariableType.function;
							func.functioninfo.expected_args = args.ToArray();
							func.functioninfo.functiontype = FunctionType.guscriptfunction;
							c++;

							if (tokens[c].Type != TokenType.call)
							{
								ErrorAnn($"Expected function identifier (pos {c})");
								return nil;
							}
							func.functioninfo.region_link = int.Parse(tokens[c].cont);
							func.ReadOnly = true;

							c++;

							if (!variables.ContainsKey(funcname))
							{
								variables.Add(funcname,func);
							} else
							{
								ErrorAnn($"Function '{funcname}' is already declared (pos {tokens[c].pos})");
								return nil;
							}

						}
						break;
						//break;
					default:
						ErrorAnn($"Unexpected '{tokens[c].cont}' (pos {tokens[c].pos})");
						parsing = false;
						break;
				}
			}

			return nil;
		}
	}
}
