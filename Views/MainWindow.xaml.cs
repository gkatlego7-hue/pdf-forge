using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PdfForge.Models;
using PdfForge.ViewModels;

namespace PdfForge.Views
{
    public partial class MainWindow : Window
    {
        private PageItem? _dragItem;
        private Point _dragStart;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Thumbnails_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is FrameworkElement fe &&
                fe.DataContext is PageItem item)
            {
                _dragItem = item;
                _dragStart = e.GetPosition(null);
            }
        }

        private void Thumbnails_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (_dragItem == null || e.LeftButton != MouseButtonState.Pressed)
                return;

            var pos = e.GetPosition(null);
            if (Math.Abs(pos.X - _dragStart.X) > 5 || Math.Abs(pos.Y - _dragStart.Y) > 5)
            {
                DragDrop.DoDragDrop(this, _dragItem, DragDropEffects.Move);
                _dragItem = null;
            }
        }

        private void Thumbnails_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(typeof(PageItem)))
            {
                e.Effects = DragDropEffects.Move;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }

        private void Thumbnails_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(typeof(PageItem)))
                return;

            var droppedItem = e.Data.GetData(typeof(PageItem)) as PageItem;
            if (droppedItem == null)
                return;

            var vm = DataContext as MainViewModel;
            if (vm == null)
                return;

            var target = GetDropTarget(e.GetPosition(sender as IInputElement));
            if (target == null || target == droppedItem)
                return;

            var pages = vm.Pages;
            int oldIndex = pages.IndexOf(droppedItem);
            int newIndex = pages.IndexOf(target);

            if (oldIndex < 0 || newIndex < 0 || oldIndex == newIndex)
                return;

            pages.Move(oldIndex, newIndex);
            e.Handled = true;
        }

        private PageItem? GetDropTarget(Point position)
        {
            var hit = VisualTreeHelper.HitTest(this, position);
            if (hit == null)
                return null;

            var element = hit.VisualHit;
            while (element != null)
            {
                if (element is FrameworkElement fe && fe.DataContext is PageItem item)
                    return item;
                element = VisualTreeHelper.GetParent(element);
            }
            return null;
        }
    }
}
