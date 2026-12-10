using System;
using UnityEngine;

namespace ARHunt.Data
{
    /// <summary>One page of the "How to play" guide.</summary>
    [Serializable]
    public class RulesPage
    {
        public string title;
        [TextArea(4, 12)] public string body;

        public RulesPage() { }
        public RulesPage(string title, string body) { this.title = title; this.body = body; }
    }
}
