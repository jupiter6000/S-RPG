using System;
using System.Collections.Generic;
using UnityEngine;

// The Tutorial's pages (Phase 1.5 8.3): text only, edited in the Inspector.
// Bodies accept TextMesh Pro rich text (<b>, <color=#...>, line breaks).
[CreateAssetMenu(fileName = "TutorialContent", menuName = "S-RPG/Presentation/Tutorial Content")]
public class TutorialContent : ScriptableObject
{
    // 8.3 / 11.5: exactly five pages.
    public const int RequiredPageCount = 5;

    [Serializable]
    public class Page
    {
        public string title;
        [TextArea(6, 20)] public string body;
        [Tooltip("Optional picture shown beside the text (8.2: text, icons and simple illustrations).")]
        public Sprite illustration;
    }

    [SerializeField] private List<Page> pages = new();

    public int PageCount => pages.Count;

    public Page GetPage(int index) =>
        index >= 0 && index < pages.Count ? pages[index] : null;
}
