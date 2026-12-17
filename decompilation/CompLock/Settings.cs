using System;
using System.IO;
using System.Text;

namespace CompLock;

internal sealed class Settings
{
	public string Game;

	private static string File_ => Path.Combine(Web.DataDir, "settings.json");

	public static Settings Load()
	{
		Settings settings = new Settings();
		try
		{
			if (!File.Exists(File_))
			{
				return settings;
			}
			if (Json.Parse(File.ReadAllText(File_, Encoding.UTF8)) is JObj jObj)
			{
				settings.Game = jObj.Str("game");
			}
		}
		catch
		{
		}
		return settings;
	}

	public void Save()
	{
		try
		{
			JObj jObj = new JObj();
			jObj["game"] = Game;
			Directory.CreateDirectory(Web.DataDir);
			File.WriteAllText(File_, Json.Write(jObj), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		}
		catch
		{
		}
	}

	public string Citadel()
	{
		string text = Steam.CitadelOf(Environment.GetEnvironmentVariable("COMPLOCK_GAME")) ?? Steam.CitadelOf(Game);
		return text ?? Steam.FindGame();
	}
}
