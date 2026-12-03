// 알림 영역(시계 옆 ^) 아이콘 하나. 클릭하든 우클릭하든 같은 작은 메뉴가 뜬다.
using System;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;

namespace PeekabooFriends
{
    static class Tray
    {
        static System.Windows.Forms.NotifyIcon icon;
        static Window anchor;      // 메뉴가 바깥을 누르면 닫히도록 잠깐 앞으로 오는 보이지 않는 창
        static ContextMenu menu;
        static TextBlock countText;
        static MenuItem hideItem, addItem;

        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);

        // 둥근 모서리 · 옅은 그림자 · 넉넉한 줄 간격의 메뉴 모양
        const string MenuXaml = @"
<ContextMenu xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
             xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' HasDropShadow='False'>
  <ContextMenu.Template>
    <ControlTemplate TargetType='ContextMenu'>
      <Border Margin='10' Background='White' CornerRadius='14' BorderBrush='#ECE6EA' BorderThickness='1' Padding='6' MinWidth='230'>
        <Border.Effect><DropShadowEffect BlurRadius='16' ShadowDepth='3' Opacity='0.16' Color='#3A2840'/></Border.Effect>
        <StackPanel IsItemsHost='True'/>
      </Border>
    </ControlTemplate>
  </ContextMenu.Template>
  <ContextMenu.Resources>
    <Style TargetType='MenuItem'>
      <Setter Property='Foreground' Value='#2E2A33'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='MenuItem'>
            <Border x:Name='b' Height='36' CornerRadius='9' Padding='12,0' Background='Transparent'>
              <DockPanel>
                <TextBlock DockPanel.Dock='Right' Text='{TemplateBinding InputGestureText}' Foreground='#A59EAD' VerticalAlignment='Center' Margin='16,0,0,0'/>
                <ContentPresenter ContentSource='Header' VerticalAlignment='Center' RecognizesAccessKey='False'/>
              </DockPanel>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='b' Property='Background' Value='#F7EFF3'/></Trigger>
              <Trigger Property='IsEnabled' Value='False'><Setter Property='Foreground' Value='#B7B0BC'/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style TargetType='Separator'>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='Separator'><Border Height='1' Background='#F0EAEE' Margin='8,5'/></ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
  </ContextMenu.Resources>
</ContextMenu>";

        public static void Start()
        {
            try
            {
                icon = new System.Windows.Forms.NotifyIcon
                {
                    Icon = MakeTrayIcon(),
                    Text = Program.AppName,
                    Visible = true
                };
                icon.MouseUp += (s, e) => Application.Current.Dispatcher.BeginInvoke(new Action(Open));
                Application.Current.Exit += delegate { Stop(); };
                Application.Current.Dispatcher.BeginInvoke(new Action(Build), System.Windows.Threading.DispatcherPriority.ApplicationIdle); // 처음 누를 때 늦지 않게 미리 만들어 둠
            }
            catch { icon = null; } // 아이콘을 못 만들어도 친구들은 그대로 동작
        }

        // 알림 영역 크기(보통 16px, 배율에 따라 20·24px)에 맞춰 친구 얼굴을 꽉 차게 그린 아이콘
        static System.Drawing.Icon MakeTrayIcon()
        {
            try
            {
                int px = System.Windows.Forms.SystemInformation.SmallIconSize.Width;
                var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
                enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(Tools.IconFrame(px)));
                using (var ms = new System.IO.MemoryStream())
                {
                    enc.Save(ms); ms.Position = 0;
                    using (var bmp = new System.Drawing.Bitmap(ms)) return System.Drawing.Icon.FromHandle(bmp.GetHicon());
                }
            }
            catch { return System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location); }
        }

        // 알림 영역에 잠깐 뜨는 안내 (예: 업데이트 완료)
        public static void Notify(string text)
        {
            try { if (icon != null) icon.ShowBalloonTip(4000, Program.AppName, text, System.Windows.Forms.ToolTipIcon.Info); } catch { }
        }

        public static void Stop()
        {
            if (icon == null) return;
            icon.Visible = false;
            icon.Dispose();
            icon = null;
        }

        static MenuItem Add(string header, Action click)
        {
            var mi = new MenuItem { Header = header };
            mi.Click += delegate { click(); };
            menu.Items.Add(mi);
            return mi;
        }

        static void Build()
        {
            menu = (ContextMenu)XamlReader.Parse(MenuXaml);
            menu.FontFamily = Look.Soft;
            menu.FontSize = 14;

            // 맨 위: 앱 이름 · 지금 나와 있는 친구 수
            var head = new DockPanel { Margin = new Thickness(12, 6, 12, 6) };
            countText = new TextBlock { FontSize = 12.5, Foreground = new SolidColorBrush(Color.FromRgb(0x9A, 0x93, 0xA3)), VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(countText, Dock.Right);
            head.Children.Add(countText);
            head.Children.Add(new TextBlock { Text = Program.AppName, FontFamily = Look.Cute, FontSize = 16, VerticalAlignment = VerticalAlignment.Center });
            menu.Items.Add(new MenuItem { Header = head, IsHitTestVisible = false, Focusable = false });
            menu.Items.Add(new Separator());

            hideItem = Add("친구들 숨기기", () => Party.SetHidden(!Party.Hidden));
            Add("모두 작업표시줄로 불러오기", Party.BringAllHome);
            menu.Items.Add(new Separator());
            Add("다시 고르기…", Party.PutAllAway);
            addItem = Add("친구 더 데려오기…", () => { var f = Party.Figures.FirstOrDefault(); if (f != null) f.AddFriend(); });
            menu.Items.Add(new Separator());
            // 친구들을 숨겨 둔 동안에도 설정을 바꿀 수 있게
            Add("설정…", () => { if (Party.Cfg != null && !Party.Restarting && !Picker.Busy) SettingsWindow.Open(Party.Cfg, null); });
            Add("닫기", Party.CloseAll);
        }

        static void Open()
        {
            if (Party.Figures.Count == 0 || Party.Restarting || Picker.Busy) return; // 다시 고르는 중이거나 고르기 창이 열려 있음
            if (menu == null) Build();
            if (anchor == null)
            {
                anchor = new Window
                {
                    Width = 1, Height = 1, Left = -10000, Top = -10000, WindowStyle = WindowStyle.None, AllowsTransparency = true,
                    Background = Brushes.Transparent, ShowInTaskbar = false, Topmost = true, ShowActivated = true
                };
                anchor.SourceInitialized += delegate
                {
                    var h = new WindowInteropHelper(anchor).Handle;
                    SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x80); // Alt+Tab 에서 숨김
                };
                anchor.Closing += (s, e) => { if (!Party.Exiting && Party.Figures.Count > 0) e.Cancel = true; }; // Alt+F4 로 닫히지 않게
                anchor.Show();
            }
            int n = Party.Figures.Count;
            countText.Text = "친구 " + n + "명";
            hideItem.Header = Party.Hidden ? "친구들 보이기" : "친구들 숨기기";
            addItem.IsEnabled = n < Party.Max;
            addItem.Header = n < Party.Max ? "친구 더 데려오기…" : "친구 더 데려오기 (최대 " + Party.Max + "명)";
            anchor.Activate();
            SetForegroundWindow(new WindowInteropHelper(anchor).Handle);
            menu.PlacementTarget = anchor;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
            menu.IsOpen = true;
        }
    }
}
