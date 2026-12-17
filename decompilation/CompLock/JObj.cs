using System.Collections.Generic;

namespace CompLock;

internal sealed class JObj
{
	public readonly List<string> Keys = new List<string>();

	private readonly Dictionary<string, object> map = new Dictionary<string, object>();

	public object this[string k]
	{
		get
		{
			if (!map.TryGetValue(k, out var value))
			{
				return null;
			}
			return value;
		}
		set
		{
			if (!map.ContainsKey(k))
			{
				Keys.Add(k);
			}
			map[k] = value;
		}
	}

	public int Count => Keys.Count;

	public bool Has(string k)
	{
		return map.ContainsKey(k);
	}

	public void Remove(string k)
	{
		if (map.Remove(k))
		{
			Keys.Remove(k);
		}
	}

	public string Str(string k)
	{
		return this[k] as string;
	}

	public JObj Obj(string k)
	{
		return this[k] as JObj;
	}

	public List<object> Arr(string k)
	{
		return this[k] as List<object>;
	}

	public bool Bool(string k)
	{
		object obj = this[k];
		if (obj is bool)
		{
			return (bool)obj;
		}
		return false;
	}

	public double Num(string k, double fallback)
	{
		object obj = this[k];
		if (!(obj is double))
		{
			return fallback;
		}
		return (double)obj;
	}

	public long Long(string k)
	{
		return (long)Num(k, 0.0);
	}

	public void Assign(JObj other)
	{
		if (other == null)
		{
			return;
		}
		foreach (string key in other.Keys)
		{
			this[key] = other[key];
		}
	}

	public List<JObj> Objs(string k)
	{
		List<JObj> list = new List<JObj>();
		List<object> list2 = Arr(k);
		if (list2 != null)
		{
			foreach (object item in list2)
			{
				if (item is JObj)
				{
					list.Add((JObj)item);
				}
			}
		}
		return list;
	}
}
