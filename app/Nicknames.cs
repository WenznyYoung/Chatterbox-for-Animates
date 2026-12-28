using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Chatterbox;

public partial class MainWindow
{
    void CompanionRow(string role, StackPanel info, Button auth, Button create)
    {
        var editor = new StackPanel { Visibility=Visibility.Collapsed };
        var title = T("Nicknames","昵称","ニックネーム");
        var caption = Label("",13,Muted,true);
        var arrow = Glyph("M5 8L11 14 17 8",Muted);
        arrow.Margin = new Thickness(4,0,0,0);
        arrow.Width = 18;
        arrow.Height = 18;
        arrow.RenderTransformOrigin = new Point(.5,.5);
        var toggle = Btn("",() =>
        {
            bool open = editor.Visibility == Visibility.Collapsed;
            editor.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            arrow.RenderTransform = new RotateTransform(open ? 180 : 0);
            if (open) editor.Dispatcher.InvokeAsync(()=>editor.BringIntoView());
        });
        var header = Row();
        header.Children.Add(caption);
        header.Children.Add(arrow);
        toggle.Content = header;
        toggle.Background = Brushes.Transparent;
        toggle.Padding = new Thickness(6,7,6,7);
        Describe(toggle,role+" · "+title);
        Add(Item(WithInitialBadge(role,info),toggle,auth,create),11);
        Body.Children.Add(editor);
        editor.Margin = new Thickness(44,6,0,4);
        var tags = new WrapPanel();
        var hint = Label(T("Used for Smart order in all groups. Add one nickname at a time.",
            "所有群聊的智能排序共用这些昵称。每次添加一个。",
            "すべてのグループのスマート発言順に使います。1つずつ追加してください。"),12);
        var error = Label("",13,Gold);
        editor.Children.Add(tags);
        editor.Children.Add(hint);
        editor.Children.Add(error);

        void StoreNames(List<string> names)
        {
            var old = account.Nicknames.GetValueOrDefault(role);
            if (names.Count==0) account.Nicknames.Remove(role);
            else account.Nicknames[role]=names;
            try { Save(); }
            catch
            {
                if (old==null) account.Nicknames.Remove(role);
                else account.Nicknames[role]=old;
                throw;
            }
            Render();
        }

        void Render()
        {
            var custom = account.Nicknames.GetValueOrDefault(role) ?? [];
            caption.Text = title + (custom.Count==0 ? "" : $" · {custom.Count}");
            Empty(tags);
            error.Text="";
            error.Visibility=Visibility.Collapsed;
            foreach (var name in account.NamesFor(role))
            {
                bool original = name==role;
                var text = Label(name,13,original ? Muted : Mint,true);
                text.MaxWidth=240;
                var line = Row();
                line.Children.Add(text);
                var tag = new Border { Child=line,CornerRadius=new CornerRadius(8),MinHeight=32,
                    Padding=new Thickness(11,0,original?11:1,0),Margin=new Thickness(0,0,6,6) };
                tag.SetResourceReference(BackgroundProperty,original ? "Control" : "Tint");
                if (!original)
                {
                    var remove = Btn("",()=>StoreNames(custom.Where(n=>n!=name).ToList()));
                    remove.Content = new System.Windows.Shapes.Path { Data=Geometry.Parse("M1 1L11 11 M11 1L1 11"),
                        StrokeThickness=1.5,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round };
                    ((FrameworkElement)remove.Content).SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty,Mint);
                    remove.Margin=new Thickness(2,0,0,0);
                    remove.Padding=new Thickness(8);
                    remove.Background=Brushes.Transparent;
                    Describe(remove,T("Remove ","移除昵称 ","削除 ")+name);
                    line.Children.Add(remove);
                }
                tags.Children.Add(tag);
            }

            var add = Btn(T("+ Add","+ 添加","＋ 追加"),()=>Edit(custom));
            add.Margin=new Thickness(0,0,0,6);
            add.Padding=new Thickness(10,5,10,5);
            add.FontSize=13;
            add.MinHeight=32;
            Describe(add,T("Add nickname","添加昵称","ニックネームを追加"));
            tags.Children.Add(add);
        }

        void Edit(List<string> custom)
        {
            tags.Children.RemoveAt(tags.Children.Count-1);
            var row = Row();
            row.Margin = new Thickness(0,0,0,6);
            var input = new TextBox { Width=146,Padding=new Thickness(8,6,8,6) };
            Describe(input,role+" · "+title);
            void Invalid(string reason)
            {
                error.Text=reason;
                error.Visibility=Visibility.Visible;
                input.Focus();
                input.SelectAll();
                error.Dispatcher.InvokeAsync(()=>error.BringIntoView());
            }
            var save = Btn(T("Add","添加","追加"),() =>
            {
                var name = input.Text.Trim().Normalize();
                if (name.Length is 0 or >32 || !name.Any(char.IsLetterOrDigit) ||
                    name.IndexOfAny(['@',',','，','、',';','；','|','\n','\r','\t'])>=0)
                {
                    Invalid(T("Use one nickname (1–32 characters) with a letter or number. Omit @ and separators.",
                        "请填一个含字母、文字或数字的昵称，最多 32 个字符，无需 @ 或分隔符。",
                        "文字か数字を含む32文字以内のニックネームを1つ入力してください。@ や区切り記号は不要です。"));
                    return;
                }
                if (account.NameOwner(name) is string owner)
                {
                    Invalid(owner==role ? T("Already on this list.","列表中已有这个名字。","すでに登録されています。")
                        : T($"Already used by {owner}.",$"这个名字已被 {owner} 使用。",$"{owner} がすでに使用しています。"));
                    return;
                }
                StoreNames([..custom,name]);
            });
            Tint(save);
            var cancel = Btn(T("Cancel","取消","キャンセル"),Render);
            save.Padding=cancel.Padding=new Thickness(10,6,10,6);
            input.TextChanged += (_,_)=>error.Visibility=Visibility.Collapsed;
            row.Children.Add(input);
            row.Children.Add(save);
            row.Children.Add(cancel);
            input.KeyDown += (_,e) =>
            {
                if (e.Key is not (Key.Enter or Key.Escape)) return;
                e.Handled=true;
                (e.Key==Key.Enter ? save : cancel).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            };
            tags.Children.Add(row);
            input.Focus();
        }
        Render();
    }
}
