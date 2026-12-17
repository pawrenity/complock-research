using System;
using System.Collections.Generic;
using System.IO;
using System.Net;

namespace CompLock;

internal sealed class PartStream : Stream
{
	private readonly List<string> urls;

	private readonly Action<int> tick;

	private int next;

	private HttpWebRequest req;

	private HttpWebResponse resp;

	private Stream cur;

	public long Total;

	public override bool CanRead => true;

	public override bool CanSeek => false;

	public override bool CanWrite => false;

	public override long Length
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	public override long Position
	{
		get
		{
			throw new NotSupportedException();
		}
		set
		{
			throw new NotSupportedException();
		}
	}

	public PartStream(List<string> urls, Action<int> tick)
	{
		this.urls = urls;
		this.tick = tick;
	}

	public override int Read(byte[] buffer, int offset, int count)
	{
		int num;
		while (true)
		{
			if (cur == null)
			{
				if (next >= urls.Count)
				{
					return 0;
				}
				req = Web.Request(Web.Base + urls[next++], 30000);
				resp = (HttpWebResponse)req.GetResponse();
				cur = resp.GetResponseStream();
			}
			num = cur.Read(buffer, offset, count);
			if (num > 0)
			{
				break;
			}
			cur.Dispose();
			resp.Close();
			cur = null;
			resp = null;
		}
		Total += num;
		tick(num);
		return num;
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			if (cur != null && req != null)
			{
				try
				{
					req.Abort();
				}
				catch
				{
				}
			}
			if (cur != null)
			{
				cur.Dispose();
			}
			if (resp != null)
			{
				resp.Close();
			}
		}
		base.Dispose(disposing);
	}

	public override void Flush()
	{
	}

	public override long Seek(long offset, SeekOrigin origin)
	{
		throw new NotSupportedException();
	}

	public override void SetLength(long value)
	{
		throw new NotSupportedException();
	}

	public override void Write(byte[] buffer, int offset, int count)
	{
		throw new NotSupportedException();
	}
}
