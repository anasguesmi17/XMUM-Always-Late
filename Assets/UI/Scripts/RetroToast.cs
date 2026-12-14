using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pop-up message banner ("SCOOTER COLLECTED!", "RAIN! FIND SHELTER!", tutorial tips).
// Messages wait in a queue and are shown one after another.
public sealed class RetroToast : MonoBehaviour
{
    private struct Message
    {
        public string Text;
        public Color Background;
        public Color Foreground;
    }

    [SerializeField] private GameObject box;
    [SerializeField] private Image background;
    [SerializeField] private TMP_Text label;
    [SerializeField, Min(0.5f)] private float seconds = 2.4f;

    private readonly Queue<Message> queue = new Queue<Message>();
    private string current;
    private float until;

    public void Show(string text, Color backgroundColor, Color textColor, bool urgent = false)
    {
        if (string.IsNullOrWhiteSpace(text) || text == current)
            return;

        foreach (Message waiting in queue)
            if (waiting.Text == text)
                return;

        var message = new Message { Text = text, Background = backgroundColor, Foreground = textColor };
        if (urgent)
        {
            queue.Clear();
            Display(message);
            return;
        }

        if (queue.Count < 4)
            queue.Enqueue(message);
        if (current == null)
            ShowNext();
    }

    public void Clear()
    {
        queue.Clear();
        current = null;
        if (box != null)
            box.SetActive(false);
    }

    private void Awake()
    {
        if (box != null)
            box.SetActive(false);
    }

    private void Update()
    {
        if (current != null && Time.unscaledTime >= until)
        {
            current = null;
            box.SetActive(false);
            ShowNext();
        }
    }

    private void ShowNext()
    {
        if (queue.Count > 0)
            Display(queue.Dequeue());
    }

    private void Display(Message message)
    {
        current = message.Text;
        label.text = message.Text;
        label.color = message.Foreground;
        background.color = message.Background;
        box.SetActive(false); // re-enabling replays the pop-in animation
        box.SetActive(true);
        RetroAudio.Play(RetroAudio.Pop);
        until = Time.unscaledTime + seconds;
    }
}
