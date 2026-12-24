using System;
using System.Collections.Generic;
using System.Text;
using static guscript.Form1;

namespace guscript
{

	internal class Parser(List<Region> _regions)
	{
		public StringBuilder about = new StringBuilder();

		public List<(string name, Variable variable)> built_in;

		public List<Region> regions { get; } = _regions;
		public void Build()
		{
			built_in = new List<(string name, Variable variable)>()
			{
				new("line",new Variable{
					ReadOnly = true,
					Type = VariableType.function,
					functioninfo = new(
						FunctionType.cs,
						new string[]{ "text"},
						(args) => {
							ConsoleLine(args["text"].Value);
							return new Variable(VariableType.nil,"");
						}, 0
					){
					},
					Value = "anon_cs__line"
				}),
				new("typeof",new Variable{
					ReadOnly = true,
					Type = VariableType.function,
					functioninfo = new(
						FunctionType.cs,
						new string[]{ "var" },
						(args) => {
							return new Variable(VariableType.str,args["var"].Type switch {
								VariableType.number => "number",
								VariableType.str => "string",
								VariableType.function => "func",

								_ => "unknown"
							});
						}, 0 
					),
					Value = "anon_cs__typeof"
				}),
			};
			foreach (var b in built_in)
			{
				regions[0].Variables.Add(b.name, b.variable);
			}
		}

		public void ErrorAnn(string message) => about.AppendLine($" -- ERROR: {message}");
		public void ConsoleLine(string message) => about.AppendLine($"-- {message}");

		public Variable Get(int region, ref int c, out bool m)
		{
			m = false;
			var r = regions[region];
			var tokens = r.Tokens;
			var variables = r.Variables;

			var nil = new Variable(VariableType.nil, "");

			Variable calc(ref int c, Variable v, out bool u, Token op)
			{
				u = false;
				c++;

				var ro = Get(region, ref c, out bool h);
				if (!h) return nil;

				if (v.Type == ro.Type)
				{
					var left = int.Parse(v.Value);
					int right = int.Parse(ro.Value);
					if (op.Value == "/" && right == 0)
					{
						ErrorAnn($"Unable to divide by zero (line {tokens[c].Pos.line})");
						return nil;
					}

					var ret = new Variable(VariableType.number, (op.Value switch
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
					ErrorAnn($"Unable to convert '{ro.Value}' ({get_type(ro)}) to {get_type(v)} (line {tokens[c].Pos.line})");
					return nil;
				}
			}

			if (tokens[c].Type == TokenType.str)
			{
				m = true;
				var u = new Variable(VariableType.str, tokens[c].Value);
				c++;
				return u;
			}
			else if (tokens[c].Type == TokenType.number)
			{
				m = true;
				var u = new Variable(VariableType.number, tokens[c].Value);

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
				if (variables.ContainsKey(tokens[c].Value))
				{
					var v = variables[tokens[c].Value];
					if (v.Type == VariableType.function)
					{
						c++;
						if (tokens[c].Type != TokenType.l_paren)
						{
							m = true;
							return v;
						}

						//if (!h) { return nil; }

						switch (v.functioninfo.functiontype)
						{
							case FunctionType.cs:
								{
									var args = GetArgs(region, ref c, v, out bool h);
									if (!h) { return nil; }

									if (args.Count > v.functioninfo.expected_args.Length)
									{
										ErrorAnn($"Provided too many args (line {tokens[c].Pos.line})");
										return nil;
									}
									else if (args.Count < v.functioninfo.expected_args.Length)
									{
										ErrorAnn($"Provided not enough args (line {tokens[c].Pos.line})");
										return nil;
									}
									var u = (v.functioninfo.func.Invoke(args));
									c++;
									m = true;
									return u;
								}
							//break;
							case FunctionType.gs:
								{
									var args = GetArgs(region, ref c, v, out bool h);
									if (!h) { return nil; }

									if (args.Count > v.functioninfo.expected_args.Length)
									{
										ErrorAnn($"Provided too many args (line {tokens[c].Pos.line})");
										return nil;
									}
									else if (args.Count < v.functioninfo.expected_args.Length)
									{
										ErrorAnn($"Provided not enough args (line {tokens[c].Pos.line})");
										return nil;
									}

									foreach (var arg in args)
									{
										regions[v.functioninfo.region_link].Variables.Add(arg.Key, arg.Value);
									}

									var u = Parse(v.functioninfo.region_link, out bool gg);
									if (!gg) return nil;

									regions[v.functioninfo.region_link].Variables.Clear();

									c++;
									m = true;
									return u;
								}
								//break;
						}
						c++;

					}
					else
					{
						var u = variables[tokens[c].Value];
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

				}
				else
				{
					ErrorAnn($"Unknown variable (line {tokens[c].Pos.line})");
					c++;
					//m = true;
					return nil;
				}
			}

			ErrorAnn($"Unable to resolve variable type (line {tokens[c].Pos.line}, ch {tokens[c].Pos.ch}) --> '{tokens[c].Value}'");
			c++;
			return nil;
		}
		public Dictionary<string, Variable> GetArgs(int region, ref int c, Variable v, out bool m)
		{
			m = true;
			var r = regions[region];
			var tokens = r.Tokens;

			var nil = new Variable(VariableType.nil, "");
			var args = new Dictionary<string, Variable>();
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
		public string get_type(Variable variable) => variable.Type switch
		{
			VariableType.number => "number",
			VariableType.str => "string",
			VariableType.function => "func",

			_ => "unknown"
		};
		
	
		public Variable Parse(int region, out bool m)
		{
			bool parsing = true;
			int c = 0;
			m = false;

			var r = regions[region];
			var tokens = r.Tokens;
			var variables = r.Variables;
			var nil = new Variable(VariableType.nil, "");

			bool Expect(TokenType exptype)
			{
				if (c + 1 < tokens.Count &&
					tokens[c + 1].Type != exptype)
				{
					ErrorAnn($"Expected '{exptype}' (line {tokens[c].Pos.line}, ch {tokens[c].Pos.ch})");
					ConsoleLine("stopped parsing");
					return false;
				}
				c++;
				return true;
			}
			//List<Node> nodes = new List<Node>();
			while (c < tokens.Count && parsing)
			{
				Token startToken = tokens[c];
				switch (startToken.Type)
				{
					case TokenType.semicolon:
						c++;
						break;
					case TokenType.variable_defining:
						switch (startToken.Value)
						{
							case "local":
								{
									if (!Expect(TokenType.variable)) return nil;

									var varname = tokens[c].Value;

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
										ErrorAnn($"Variable '{varname}' is already declared (line {tokens[c].Pos.line})");
										return nil;
									}
								}
								break;
							case "const":
								{
									if (!Expect(TokenType.variable)) return nil;

									var varname = tokens[c].Value;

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
										ErrorAnn($"Variable '{varname}' is already declared (line {tokens[c].Pos.line})");
									}
								}
								break;
						}
						break;
					case TokenType.variable:

						if (variables.ContainsKey(tokens[c].Value))
						{
							var v = tokens[c].Value;
							c++;

							if (c >= tokens.Count)
							{
								ErrorAnn($"Unexpected <END OF FILE> (line {tokens[c-1].Pos.line}, ch {tokens[c-1].Pos.ch})");
								return nil;
							}

							switch (tokens[c].Type)
							{
								case TokenType.l_paren:
									if (variables[v].Type != VariableType.function)
									{
										ErrorAnn($"Variable '{v}' is not a function (line {tokens[c].Pos.line}, ch {tokens[c].Pos.ch})");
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
										case FunctionType.cs:
											{
												var args = GetArgs(region, ref c, variables[v], out bool h);
												if (!h) { return nil; }

												if (args.Count > variables[v].functioninfo.expected_args.Length)
												{
													ErrorAnn($"Provided too many args (line {tokens[c].Pos.line})");
													return nil;
												}
												else if (args.Count < variables[v].functioninfo.expected_args.Length)
												{
													ErrorAnn($"Provided not enough args (line {tokens[c].Pos.line})");
													return nil;
												}
												variables[v].functioninfo.func.Invoke(args);
												c++;
												//m = true;
												//r eturn u;
											}
											break;
										case FunctionType.gs:
											{
												var args = GetArgs(region, ref c, variables[v], out bool h);
												if (!h) { return nil; }

												if (args.Count > variables[v].functioninfo.expected_args.Length)
												{
													ErrorAnn($"Provided too many args (line {tokens[c].Pos.line})");
													return nil;
												}
												else if (args.Count < variables[v].functioninfo.expected_args.Length)
												{
													ErrorAnn($"Provided not enough args (line {tokens[c].Pos.line})");
													return nil;
												}
												foreach (var arg in args)
												{
													regions[variables[v].functioninfo.region_link].Variables.Add(arg.Key, arg.Value);
												}
												Parse(variables[v].functioninfo.region_link, out bool gg);
												if (!gg) return nil;

												regions[variables[v].functioninfo.region_link].Variables.Clear();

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
									if (variables[v].ReadOnly)
									{
										ErrorAnn($"Variable '{v}' is read only (line {tokens[c].Pos.line}, ch {tokens[c].Pos.ch})");
										return nil;
									}

									if (variables[v].Type == VariableType.number)
									{
										var a = variables[v];
										a.Value = (int.Parse(variables[v].Value) + 1).ToString();
										variables[v] = a;
										c++;
									}
									else
									{
										ErrorAnn($"Variable '{v}' is not a number (line {tokens[c-1].Pos.line}, ch {tokens[c-1].Pos.ch})");
										return nil;
									}
									break;
								case TokenType.decrement:
									if (variables[v].ReadOnly)
									{
										ErrorAnn($"Variable '{v}' is read only (line {tokens[c].Pos.line}, ch {tokens[c].Pos.ch})");
										return nil;
									}

									if (variables[v].Type == VariableType.number)
									{
										var a = variables[v];
										a.Value = (int.Parse(variables[v].Value) - 1).ToString();
										variables[v] = a;
										c++;
									}
									else
									{
										ErrorAnn($"Variable '{v}' is not a number (line {tokens[c-1].Pos.line}, ch {tokens[c-1].Pos.ch})");
										return nil;
									}
									break;

								case TokenType.addto:
									if (variables[v].ReadOnly)
									{
										ErrorAnn($"Variable '{v}' is read only (line {tokens[c].Pos.line}, ch {tokens[c].Pos.ch})	");
										return nil;
									}

									if (variables[v].Type == VariableType.number)
									{
										c++;
										var right = Get(region, ref c, out bool l);
										if (!l) return nil;
										if (right.Type == VariableType.number)
										{
											var a = variables[v];
											a.Value = (int.Parse(variables[v].Value) + int.Parse(right.Value)).ToString();
											variables[v] = a;
											//c++;
										}
										else
										{
											ErrorAnn($"Identifier '{right.Value}' is not a number (line {tokens[c + 1].Pos.line}, ch  {tokens[c + 1].Pos.ch})");
											return nil;
										}
										//c++;
									}
									else if (variables[v].Type == VariableType.str)
									{
										if (tokens[c + 1].Type == TokenType.str)
										{
											var a = variables[v];
											a.Value = variables[v].Value + tokens[c + 1].Value;
											variables[v] = a;
											c++;
										}
										else
										{
											ErrorAnn($"Identifier '{tokens[c + 1].Value}' is not a string (line {tokens[c].Pos.line}, ch {tokens[c].Pos.ch})");
											return nil;
										}
										c++;
									}
									else
									{
										ErrorAnn($"Variable '{v}' is not a number (line {tokens[c - 1].Pos.line}, ch  {tokens[c - 1].Pos.ch})");
										return nil;
									}
									break;
								case TokenType.subto:
									{
										if (variables[v].ReadOnly)
										{
											ErrorAnn($"Variable '{v}' is read only (line {tokens[c].Pos.line}, ch  {tokens[c].Pos.ch})");
											return nil;
										}

										if (variables[v].Type == VariableType.number)
										{
											c++;
											var right = Get(region, ref c, out bool l);
											if (!l) return nil;
											if (right.Type == VariableType.number)
											{
												var a = variables[v];
												a.Value = (int.Parse(variables[v].Value) + int.Parse(right.Value)).ToString();
												variables[v] = a;
												//c++;
											}
											else
											{
												ErrorAnn($"Identifier '{right.Value}' is not a number (line {tokens[c+1].Pos.line}, ch {tokens[c+1].Pos.ch})");
												return nil;
											}
											//c++;
										}
										else
										{
											ErrorAnn($"Variable '{v}' is not a number (line {tokens[c - 1].Pos.line}, ch  {tokens[c - 1].Pos.ch})");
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
										}
										else
										{
											ErrorAnn($"Identifier {right.Value} is not a {get_type(variables[v])} (line {tokens[c].Pos.line}, ch {tokens[c].Pos.ch})");
											return nil;
										}
									}
									break;
								default:
									ErrorAnn($"Expected Identifier (line {tokens[c].Pos.line})");
									return nil;

							}
						}
						else
						{
							ErrorAnn($"Unknown variable (line {tokens[c].Pos.line})");
							return nil;
						}

						break;
					case TokenType.returning:
						{
							c++;

							var ret = Get(region, ref c, out bool u);
							if (!u) return nil;

							m = true;
							return ret;
						}

					case TokenType.function_defining:
						{
							if (!Expect(TokenType.variable)) return nil;
							string funcname = tokens[c].Value;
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
								args.Add(tokens[c].Value);
								c++;
							}
							func.Type = VariableType.function;
							func.functioninfo.expected_args = args.ToArray();
							func.functioninfo.functiontype = FunctionType.gs;
							c++;

							if (tokens[c].Type != TokenType.call)
							{
								ErrorAnn($"Expected function identifier (line {tokens[c].Pos.line})");
								return nil;
							}
							func.functioninfo.region_link = int.Parse(tokens[c].Value);
							func.ReadOnly = true;

							c++;

							if (!variables.ContainsKey(funcname))
							{
								variables.Add(funcname, func);
							}
							else
							{
								ErrorAnn($"Function '{funcname}' is already declared (line {tokens[c].Pos.line})");
								return nil;
							}

						}
						break;
					//break;
					default:
						ErrorAnn($"Unexpected '{tokens[c].Value}' (line {tokens[c].Pos.line})");
						parsing = false;
						break;
				}
			}

			m = true;
			return nil;
		}
	}
}
