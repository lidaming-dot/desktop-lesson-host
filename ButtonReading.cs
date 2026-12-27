// 第二份样例中独立的朗读绑定方法。控件和朗读端口仅为内存对象。
namespace LessonReview
{
    internal partial class Form1
    {
        private void AddSpeechToAllButtons()
        {
            foreach (LessonControl control in this.Controls)
            {
                if (control is ReadingButton button)
                {
                    button.Click += (sender, e) =>
                    {
                        SpeechHelper.Speak(button.Text);
                    };
                }
            }
        }
    }
}
