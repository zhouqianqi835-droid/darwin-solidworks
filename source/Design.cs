using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Shapes;
using System.Windows.Input;

public partial class Darwin : Window {
    const string bg="#101518",card="#1B2328",line="#303C43",ink="#F3F6F7",muted="#A6B6BD",green="#BEF574",soft="#233226",blue="#85CDFC";
    static Brush B(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
    static Thickness M(double x=0,double y=0,double r=0,double b=0){return new Thickness(x,y,r,b);}
    static FrameworkElement Spacer(double h){return new Border{Height=h};}
    static TextBlock Txt(string s,double size=13,string color=ink,bool bold=false){
        return new TextBlock{Text=s,FontSize=size,Foreground=B(color),TextWrapping=TextWrapping.Wrap,
            FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center};
    }
    static TextBlock Cap(string s,string color=muted){
        var t=Txt(s,11,color,true);t.FontFamily=new FontFamily("Consolas");return t;
    }
    static Border Box(UIElement child,string fill=card,int pad=12,int radius=9){
        return new Border{Background=B(fill),Child=child,Padding=new Thickness(pad),CornerRadius=new CornerRadius(radius)};
    }
    static StackPanel Stack(params UIElement[] items){
        var p=new StackPanel();foreach(var x in items)p.Children.Add(x);return p;
    }
    static StackPanel Across(params UIElement[] items){
        var s=Stack(items);s.Orientation=Orientation.Horizontal;return s;
    }
    static DockPanel Row(UIElement body,UIElement right){
        var p=new DockPanel();DockPanel.SetDock(right,Dock.Right);p.Children.Add(right);p.Children.Add(body);return p;
    }
    static UniformGrid Cols(int n,params UIElement[] items){
        var g=new UniformGrid{Columns=n};foreach(var item in items)g.Children.Add(item);return g;
    }
    static ControlTemplate buttonTemplate;
    static Button Btn(object text,Action click,string fill=card,string color=ink,int h=32){
        if(buttonTemplate==null)buttonTemplate=(ControlTemplate)XamlReader.Parse(
            @"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
              <Border Name='shell' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}' CornerRadius='6' BorderThickness='1' BorderBrush='Transparent'>
              <ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/></Border>
              <ControlTemplate.Triggers>
              <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='shell' Property='BorderBrush' Value='#96CCA3'/></Trigger>
              <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='shell' Property='BorderBrush' Value='#57ADF9'/></Trigger>
              <Trigger Property='IsPressed' Value='True'><Setter TargetName='shell' Property='Opacity' Value='0.62'/></Trigger>
              </ControlTemplate.Triggers></ControlTemplate>");
        var b=new Button{Content=text,Template=buttonTemplate,Foreground=B(color),FontSize=12,Background=B(fill),
            Height=h,Margin=new Thickness(2),Padding=M(8,0,8,0),Cursor=Cursors.Hand,FontWeight=FontWeights.SemiBold};
        b.Click+=(s,e)=>click();return b;
    }
    static readonly Dictionary<string,string> paths=new Dictionary<string,string>{
        {"cube","M2 6 L12 1 22 6 22 18 12 23 2 18 Z M2 6 L12 11 22 6 M12 11 V23"},
        {"pen","M2 22 L4 15 17 2 22 7 9 20 Z M4 15 L9 20 M14 5 L19 10 M13 22 H23"},
        {"extrude","M2 10 L12 6 22 10 12 15 Z M2 10 V18 L12 23 22 18 V10 M12 15 V23 M12 10 V1 M8 5 L12 1 16 5"},
        {"cut","M2 8 L8 5 M16 5 L22 8 12 13 2 8 2 17 12 22 22 17 V8 M12 13 V22 M12 1 V9 M8 5 L12 9 16 5"},
        {"arc","M2 22 V13 Q2 2 13 2 H22 M8 22 V14 Q8 8 14 8 H22"},
        {"bevel","M2 22 V13 L13 2 H22 M8 22 V15 L15 8 H22"},
        {"hole","M12 2 A10 10 0 1 0 12.01 2 M12 7 A5 5 0 1 0 12.01 7 M12 0 V5 M12 19 V24 M0 12 H5 M19 12 H24"},
        {"dim","M2 4 V20 M22 4 V20 M2 12 H22 M6 8 L2 12 6 16 M18 8 L22 12 18 16"},
        {"line","M5 19 L19 5 M2 17 H6 V21 H2 Z M18 3 H22 V7 H18 Z"},
        {"plane","M2 16 L10 7 H22 L14 16 Z M12 12 V1 M8 5 L12 1 16 5 M12 18 V22"},
        {"fit","M2 9 V2 H9 M15 2 H22 V9 M2 15 V22 H9 M15 22 H22 V15 M8 8 H16 V16 H8 Z"},
        {"grid","M2 2 H9 V9 H2 Z M15 2 H22 V9 H15 Z M2 15 H9 V22 H2 Z M15 15 H22 V22 H15 Z"},
        {"mirror","M12 1 V23 M8 5 L1 19 H8 Z M16 5 L23 19 H16 Z"},
        {"radial","M2 12 A10 10 0 1 1 7 21 M2 6 V12 H8 M12 9 A3 3 0 1 0 12.01 9"},
        {"circle","M12 2 A10 10 0 1 0 12.01 2 M10 12 H14 M12 10 V14"},
        {"box","M2 4 H22 V20 H2 Z M2 4 L22 20"},
        {"logo","M2 3 H11 L21 12 11 21 H2 L12 12 Z M2 9 L5 12 2 15"}
    };
    static new Viewbox Icon(string key,string color=green,int w=19){
        var p=new Path{Data=Geometry.Parse(paths[key]),Stroke=B(color),StrokeThickness=1.65,
            StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
        var c=new Canvas{Width=24,Height=24};c.Children.Add(p);
        return new Viewbox{Child=c,Width=w,Height=w,Margin=M(1,0,10,0),VerticalAlignment=VerticalAlignment.Center};
    }
}

