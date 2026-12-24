using System;
using System.Collections.Generic;
using System.Text;

namespace guscript
{
	public enum VariableType
	{
		number,
		str,
		boolean,
		function,
		nil
	}
	public enum TokenType
	{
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
		returning,

		boolean,
		eof
	}
	public enum FunctionType { 
		cs, 
		gs
	};

}
