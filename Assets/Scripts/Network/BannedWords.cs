using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 금지어를 찾거나 *로 가린다. 채팅은 가리고, 닉네임과 방 제목과 소개글은 쓰지 못하게 막는다.
/// 목록은 Assets/Resources/BannedWords.txt에 있고, 적는 방법은 그 파일 맨 위에 있다.
/// </summary>
public static class BannedWords
{
    /// <summary>방 제목에 금지어가 있을 때 보여 주는 글</summary>
    public const string TitleMessage = "방 제목에 쓸 수 없는 말이 들어 있어요";

    private const string FileName = "BannedWords";
    private const char CommentMark = '#';
    private const char WholeWordMark = '=';
    private const char ExceptionMark = '!';
    private const char MaskCharacter = '*';

    private static readonly List<string> _words = new();
    private static readonly List<string> _wholeWords = new(); // 앞뒤에 글자나 숫자가 없을 때만 금지
    private static readonly List<string> _exceptions = new();

    static BannedWords()
    {
        foreach (string line in Resources.Load<TextAsset>(FileName).text.Split('\n'))
        {
            string word = line.Trim().ToLowerInvariant();
            if (word.Length == 0 || word[0] == CommentMark) continue;

            List<string> list = word[0] switch
            {
                WholeWordMark => _wholeWords,
                ExceptionMark => _exceptions,
                _ => _words,
            };
            if (list != _words) word = word[1..].Trim();
            // 기호만 적은 줄을 넣으면 빈 단어를 찾다가 채팅이 멈춘다.
            if (word.Length > 0) list.Add(word);
        }
    }

    /// <summary>금지어가 들어 있으면 true</summary>
    public static bool IsIn(string text) => Mask(text) != text;

    /// <summary>금지어를 글자 수만큼 *로 바꾼다. 글의 길이는 그대로다. RoomChat.Clean이 부른다.</summary>
    public static string Mask(string text)
    {
        string lowerText = text.ToLowerInvariant();
        char[] result = text.ToCharArray();
        foreach (string word in _words) MaskWord(lowerText, word, false, result);
        foreach (string word in _wholeWords) MaskWord(lowerText, word, true, result);
        return new string(result);
    }

    private static void MaskWord(string text, string word, bool isWholeWord, char[] result)
    {
        for (int start = Find(text, word, 0); start >= 0; start = Find(text, word, start + 1))
        {
            int end = start + word.Length;
            if (isWholeWord && (IsLetterAt(text, start - 1) || IsLetterAt(text, end))) continue;
            if (IsInException(text, start, end)) continue;

            Array.Fill(result, MaskCharacter, start, word.Length);
        }
    }

    // 금지어가 예외 단어 안에 통째로 들어 있으면 true
    private static bool IsInException(string text, int start, int end)
    {
        foreach (string exception in _exceptions)
        {
            for (int at = Find(text, exception, 0); at >= 0 && at <= start; at = Find(text, exception, at + 1))
            {
                if (at + exception.Length >= end) return true;
            }
        }
        return false;
    }

    private static int Find(string text, string word, int from) => text.IndexOf(word, from, StringComparison.Ordinal);

    private static bool IsLetterAt(string text, int index) =>
        index >= 0 && index < text.Length && char.IsLetterOrDigit(text[index]);
}
