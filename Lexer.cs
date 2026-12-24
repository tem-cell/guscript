using System;
using System.Collections.Generic;
using System.Text;

namespace guscript
{
	internal class Lexer
	{
		public readonly Dictionary<string, TokenType> tokenslist = new Dictionary<string, TokenType>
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
			{ "return", TokenType.returning },

			{ "local", TokenType.variable_defining },
			{ "const", TokenType.variable_defining },
			{ "function", TokenType.function_defining },

			{ "{", TokenType.l_brace},
			{ "}", TokenType.r_brace},

			{ "(", TokenType.l_paren},
			{ ")", TokenType.r_paren},

			{ "false", TokenType.boolean},
			{ "true", TokenType.boolean},

			{ "->", TokenType.arrow_right},
			{ "<-", TokenType.arrow_left}
		};
		public List<Region> Build(string code)
		{
			var tokens = LexRaw(code);
			var regions = new List<Region>();
			int c = 0;

			LexRegion(tokens, regions, ref c, -1);

			return regions;
		}
		public int LexRegion(List<Token> tokens, List<Region> regions,ref int c, int parent)
		{
			Region region = new Region(parent);
			regions.Add(region);
			int r = regions.Count - 1;

			//List<int> children = new List<int>();
			while (c < tokens.Count && tokens[c].Type != TokenType.r_brace)
			{
				if (tokens[c].Type == TokenType.l_brace)
				{
					c++;

					var u = LexRegion(tokens, regions,ref c, r);
					region.Tokens.Add(new Token(TokenType.call, $"{u}"));

					region.Children.Add(u);
				}
				else
				{
					region.Tokens.Add(tokens[c]);
					c++;

				}
			}
			if (c < tokens.Count && tokens[c].Type == TokenType.r_brace) c++;
			return r;
		}

		public List<Token> LexRaw(string str)
		{
			var tokens = new List<Token>();
			var sorted = tokenslist.Keys.OrderByDescending(k => k.Length).ToList();

			int cur = 0;

			var line = 1;

			while (cur < str.Length)
			{
				if (str[cur] == '\n') { line++; cur++; continue; }
				if (str[cur] == '/' && cur + 1 < str.Length && str[cur + 1] == '/')
				{
					while (cur < str.Length && str[cur] != '\n') cur++;
					line++;
					continue;
				}
				if (char.IsWhiteSpace(str[cur])) { cur++; continue; }
				if (char.IsDigit(str[cur]))
				{
					int start = cur;
					var s = "";
					while (cur < str.Length && char.IsDigit(str[cur]))
					{
						s += str[cur];
						cur++;
					}
					tokens.Add(new Token(TokenType.number, s) { Pos = new(line, cur) });
					continue;
				}
				;
				bool m = false;
				
				foreach (var t in sorted)
				{
					if (str.Substring(cur).StartsWith(t))
					{
						tokens.Add(new Token(tokenslist[t], t) { Pos = new(line,cur) });
						cur += t.Length;
						m = true;
					}
				}
				if (m) continue;

				if (str[cur] == '"')
				{
					cur++;
					var s = "";
					while (cur < str.Length && str[cur] != '"')
					{
						s += str[cur];
						cur++;
					}
					tokens.Add(new Token(TokenType.str, s) { Pos = new(line, cur) });
					cur++;
					continue;
				}

				if (char.IsLetter(str[cur]))
				{
					int start = cur;
					var s = "";
					while (cur < str.Length && char.IsLetter(str[cur]))
					{
						s += str[cur];
						cur++;

					}
					
					tokens.Add(new Token(TokenType.variable, s) { Pos = new(line, cur) });
					continue;
				}

				return tokens;
			}
			return tokens;
		}
	}
}
