using System.Drawing;
using System.Windows.Forms;

namespace Trade.It
{
    internal sealed class FullScreenToggleButton : Button
    {
        private bool active;

        public bool Active
        {
            get => active;
            set
            {
                if (active == value)
                    return;

                active = value;
                ApplyVisualState();
            }
        }

        public FullScreenToggleButton()
        {
            ApplyVisualState();
        }

        private void ApplyVisualState()
        {
            if (active)
            {
                UseVisualStyleBackColor = false;
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 1;
                BackColor = Color.FromArgb(205, 226, 247);
                ForeColor = SystemColors.ControlText;
                FlatAppearance.BorderColor = Color.FromArgb(145, 187, 234);
                FlatAppearance.MouseOverBackColor = Color.FromArgb(190, 218, 247);
                FlatAppearance.MouseDownBackColor = Color.FromArgb(170, 205, 244);
            }
            else
            {
                // در حالت غیرفعال دقیقاً از رندر استاندارد دکمه‌های ویندوز استفاده می‌شود.
                UseVisualStyleBackColor = true;
                FlatStyle = FlatStyle.Standard;
                ForeColor = SystemColors.ControlText;
                FlatAppearance.BorderSize = 1;
            }

            Invalidate();
        }
    }
}
