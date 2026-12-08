
using System;
using System.IO;
using UnityEngine;

public static class CsvLoadLogger
{
    public static void WriteLog(
        string csvName,
        string loadType,
        string filePath
    )
    {
        string logPath = Path.Combine(
            Application.persistentDataPath,
            "Player",
            "load_log.txt"
        );

        Directory.CreateDirectory(
            Path.GetDirectoryName(logPath)
        );

        string logText =
            "日時: " + DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss") + "\n" +
            "CSV名: " + csvName + "\n" +
            "読み込み元: " + loadType + "\n" +
            "ファイルパス: " + filePath + "\n" +
            "------------------------------\n";

        File.AppendAllText(logPath, logText);
    }
}