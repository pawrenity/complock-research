using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CompLock;

internal static class Json
{
	public static object Parse(string s)
	{
		int i = 0;
		object result = Value(s, ref i);
		Skip(s, ref i);
		if (i != s.Length)
		{
			throw new FormatException("JSON: text after the value at " + i);
		}
		return result;
	}

	private static void Skip(string s, ref int i)
	{
		while (i < s.Length && (s[i] == ' ' || s[i] == '\n' || s[i] == '\r' || s[i] == '\t'))
		{
			i++;
		}
	}

	private static object Value(string s, ref int i)
	{
		Skip(s, ref i);
		if (i >= s.Length)
		{
			throw new FormatException("JSON: ended early");
		}
		char c = s[i];
		switch (c)
		{
		case '{':
		{
			JObj jObj = new JObj();
			i++;
			Skip(s, ref i);
			if (s[i] == '}')
			{
				i++;
				return jObj;
			}
			while (true)
			{
				Skip(s, ref i);
				string k = Str(s, ref i);
				Skip(s, ref i);
				if (s[i++] != ':')
				{
					break;
				}
				jObj[k] = Value(s, ref i);
				Skip(s, ref i);
				switch (s[i++])
				{
				case ',':
					break;
				case '}':
					return jObj;
				default:
					throw new FormatException("JSON: no ',' at " + i);
				}
			}
			throw new FormatException("JSON: no ':' at " + i);
		}
		case '[':
		{
			List<object> list = new List<object>();
			i++;
			Skip(s, ref i);
			if (s[i] == ']')
			{
				i++;
				return list;
			}
			while (true)
			{
				list.Add(Value(s, ref i));
				Skip(s, ref i);
				switch (s[i++])
				{
				case ',':
					break;
				case ']':
					return list;
				default:
					throw new FormatException("JSON: no ',' at " + i);
				}
			}
		}
		case '"':
			return Str(s, ref i);
		default:
		{
			if (string.CompareOrdinal(s, i, "true", 0, 4) == 0)
			{
				i += 4;
				return true;
			}
			if (string.CompareOrdinal(s, i, "false", 0, 5) == 0)
			{
				i += 5;
				return false;
			}
			if (string.CompareOrdinal(s, i, "null", 0, 4) == 0)
			{
				i += 4;
				return null;
			}
			int j;
			for (j = i; j < s.Length && "+-0123456789.eE".IndexOf(s[j]) >= 0; j++)
			{
			}
			if (j == i)
			{
				throw new FormatException("JSON: unexpected '" + c + "' at " + i);
			}
			double num = double.Parse(s.Substring(i, j - i), NumberStyles.Float, CultureInfo.InvariantCulture);
			i = j;
			return num;
		}
		}
	}

	private static string Str(string s, ref int i)
	{
		if (s[i] != '"')
		{
			throw new FormatException("JSON: no string at " + i);
		}
		StringBuilder stringBuilder = new StringBuilder();
		i++;
		while (true)
		{
			char c = s[i++];
			switch (c)
			{
			case '"':
				return stringBuilder.ToString();
			default:
				stringBuilder.Append(c);
				break;
			case '\\':
				c = s[i++];
				switch (c)
				{
				case 'n':
					stringBuilder.Append('\n');
					break;
				case 't':
					stringBuilder.Append('\t');
					break;
				case 'r':
					stringBuilder.Append('\r');
					break;
				case 'b':
					stringBuilder.Append('\b');
					break;
				case 'f':
					stringBuilder.Append('\f');
					break;
				case 'u':
					stringBuilder.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber));
					i += 4;
					break;
				default:
					stringBuilder.Append(c);
					break;
				}
				break;
			}
		}
	}

	public static string Write(object v)
	{
		StringBuilder stringBuilder = new StringBuilder();
		Write(stringBuilder, v, 0);
		stringBuilder.Append("\n");
		return stringBuilder.ToString();
	}

	private static void Write(StringBuilder b, object v, int depth)
	{
		if (v == null)
		{
			b.Append("null");
		}
		else if (v is bool)
		{
			b.Append(((bool)v) ? "true" : "false");
		}
		else if (v is string)
		{
			Quote(b, (string)v);
		}
		else if (v is JObj)
		{
			JObj jObj = (JObj)v;
			if (jObj.Count == 0)
			{
				b.Append("{}");
				return;
			}
			b.Append("{\n");
			for (int i = 0; i < jObj.Keys.Count; i++)
			{
				b.Append(' ', depth + 1);
				Quote(b, jObj.Keys[i]);
				b.Append(": ");
				Write(b, jObj[jObj.Keys[i]], depth + 1);
				b.Append((i + 1 < jObj.Keys.Count) ? ",\n" : "\n");
			}
			b.Append(' ', depth).Append('}');
		}
		else if (v is List<object>)
		{
			List<object> list = (List<object>)v;
			b.Append('[');
			for (int j = 0; j < list.Count; j++)
			{
				if (j > 0)
				{
					b.Append(", ");
				}
				Write(b, list[j], depth + 1);
			}
			b.Append(']');
		}
		else
		{
			double num = Convert.ToDouble(v, CultureInfo.InvariantCulture);
			if (num == Math.Floor(num) && Math.Abs(num) < 9000000000000000.0)
			{
				b.Append(((long)num).ToString(CultureInfo.InvariantCulture));
			}
			else
			{
				b.Append(num.ToString("R", CultureInfo.InvariantCulture));
			}
		}
	}

	private static void Quote(StringBuilder b, string s)
	{
		b.Append('"');
		foreach (char c in s)
		{
			if (c == '"')
			{
				b.Append("\\\"");
			}
			else if (c == '\\')
			{
				b.Append("\\\\");
			}
			else if (c == '\n')
			{
				b.Append("\\n");
			}
			else if (c == '\r')
			{
				b.Append("\\r");
			}
			else if (c == '\t')
			{
				b.Append("\\t");
			}
			else if (c < ' ')
			{
				StringBuilder stringBuilder = b.Append("\\u");
				int num = c;
				stringBuilder.Append(num.ToString("x4"));
			}
			else
			{
				b.Append(c);
			}
		}
		b.Append('"');
	}
}
