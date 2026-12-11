using System.Text;

namespace Uccs.Net;

public class StringId : RawId
{
	public string	Text => _Text ??= Encoding.UTF8.GetString(Bytes);
	string			_Text;
	
	public StringId()
	{
	}

	public StringId(byte[] k) : base(k)
	{
	}

	public StringId(string t) : base(Encoding.UTF8.GetBytes(t))
	{
		_Text = t;
	}

	public override string ToString()
	{
		return Text;
	}

	public static StringId Parse(string t)
	{
		return new StringId(Encoding.UTF8.GetBytes(t));
	}

}
