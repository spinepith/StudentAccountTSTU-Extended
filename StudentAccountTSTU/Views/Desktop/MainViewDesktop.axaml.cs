using Avalonia.Controls;


namespace StudentAccountTSTU.Views.Desktop {
    public partial class MainViewDesktop : UserControl {
        public MainViewDesktop() {
            InitializeComponent();
        }

        protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e) {
            base.OnAttachedToVisualTree(e);
            App.TopLevel = TopLevel.GetTopLevel(this);
        }
    }
}
