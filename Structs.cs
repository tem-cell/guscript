using System;
using System.Collections.Generic;
using System.Text;

namespace guscript
{
	public struct Token
	{
		public TokenType Type;
		public string Value;
		public (int line, int ch) Pos;
		public Token(TokenType _type, string _value)
		{
			Type = _type;
			Value = _value;
		}
	};
	public struct Variable
	{
		public string Value;
		public VariableType Type;
		public bool ReadOnly = false;
		public (
			FunctionType functiontype,
			//	bool needs_args, 
			string[] expected_args,
			//string[] expected_g_args,
			Func<Dictionary<string, Variable>, Variable> func,
			int region_link
			//VariableType returns
			) functioninfo;

		public Variable(VariableType _type, string _value) { 
			Value = _value; 
			Type = _type; 
		}
	}
	public class Region
	{
		public List<Token> Tokens = new();
		public int Parent;
		public List<int> Children = new();
		public Dictionary<string, Variable> Variables = new();
		public Region(int _parent)
		{
			Parent = _parent;
		}
	}
}
