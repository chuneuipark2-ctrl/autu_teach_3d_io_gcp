using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace gcp_Wpf.MenuWindow
{
    /// <summary>
    /// Menu_Setting.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class Menu_Setting : Window
    {
        int menuType = 0;

        MainWindow pMain;
        public Menu_Setting()
        {
            InitializeComponent();
        }

        public Menu_Setting(MainWindow parent)
        {
            pMain = parent;
            InitializeComponent();
        }

        public void Open_RelativeMenu(Point btnPos, Point parentPos, int type)
        {
            menuType = type;

            if (menuType == 1)       // Setting Page Init
            {
                Btn_Menu1.Content = cConstDefine.tr("지상반설정");
                Btn_Menu2.Content = cConstDefine.tr("크레인정보");
                Btn_Menu3.Content = cConstDefine.tr("스테이션설정");
                Btn_Menu4.Content = cConstDefine.tr("금지랙설정");
                Btn_Menu5.Visibility = Visibility.Collapsed;   // [TP2-PORT] 설정 메뉴에는 3D 항목 없음
                //Btn_Menu4.Visibility = Visibility.Visible;
            }
            else
            {
                Btn_Menu1.Content = "I/O";
                Btn_Menu2.Content = cConstDefine.tr("SRM 상태");
                Btn_Menu3.Content = "JOB" + "\nMonitor";
                Btn_Menu4.Content = "Ext\nMonitor";
                Btn_Menu5.Content = "3D MAP";                   // [TP2-PORT] 모니터 메뉴: 3D IO 뷰어
                Btn_Menu5.Visibility = Visibility.Visible;
                //Btn_Menu4.Visibility= Visibility.Collapsed;
            }

            double dpiX = VisualTreeHelper.GetDpi(this).PixelsPerInchX;
            double dpiY = VisualTreeHelper.GetDpi(this).PixelsPerInchY;

            this.Left = btnPos.X / dpiX * 96.0 - 120;
            this.Top = btnPos.Y / dpiY * 96.0 - 80;

            // [TP2-PORT] 5번째 버튼(3D MAP) 추가로 팝업이 넓어져, 모니터 버튼이 화면 오른쪽 끝에 있으면
            // 팝업 오른쪽(3D MAP)이 화면 밖으로 나감 → 화면 안에 전부 들어오도록 좌우 위치 보정.
            double screenW = SystemParameters.WorkArea.Width;
            double screenLeft = SystemParameters.WorkArea.Left;
            if (this.Left + this.Width > screenLeft + screenW) this.Left = screenLeft + screenW - this.Width;
            if (this.Left < screenLeft) this.Left = screenLeft;

            this.Show();
        }

        private void Window_Deactivated(object sender, EventArgs e)
        {
            this.Hide();
        }

        private void Btn_Menu_Click(object sender, RoutedEventArgs e)
        {
            this.Hide();

            Button btn = sender as Button;

            if (menuType == 1)       // Setting Page Init
            {
                if(btn == Btn_Menu1)
                {
                    pMain.Page_Change(4);
                }
                else if(btn == Btn_Menu2)
                {
                    pMain.Page_Change(5);
                }
                else if (btn == Btn_Menu3)
                {
                    pMain.Page_Change(6);
                }
                else if (btn == Btn_Menu4)
                {
                    pMain.Page_Change(3);
                }
            }
            else
            {
                if (btn == Btn_Menu1)
                {
                    pMain.Page_Change(9);
                }
                else if (btn == Btn_Menu2)
                {
                    pMain.Page_Change(12);
                }
                else if (btn == Btn_Menu3)
                {
                    pMain.Page_Change(10);
                }
                else if (btn == Btn_Menu4)
                {
                    pMain.Page_Change(11);
                }
                else if (btn == Btn_Menu5)                     // [TP2-PORT] 3D IO 뷰어
                {
                    pMain.Page_Change(cConstDefine.PAGE_3DIO);
                }
            }
        }
    }
}
