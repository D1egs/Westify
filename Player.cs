using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Markup;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

class Player {
 [DllImport("QueueCore.dll")] static extern int advance(int index,int count,int direction,int repeat,int slot);
 static Stream Resource(string name){return typeof(Player).Assembly.GetManifestResourceStream(name);}
 Window w;
 Player(){
  foreach(var name in new[]{"colors","styles"})Application.Current.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(Resource(name)));
  w=(Window)XamlReader.Load(Resource("ui"));
 }
 Library db;
 ListBox songs;
 TextBox search;
 Slider seek;
 MediaPlayer audio;
 Track current;
 List<Track> queue=new List<Track>();
 Random random=new Random();
 bool playing,shuffle,updating,ready;
 int repeat;
 string page="All";
 DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(300)};
 T Get<T>(string name){return (T)w.FindName(name);}
 Button Btn(string name){return Get<Button>(name);}
 void On(string name,Action action){Btn(name).Click+=delegate{action();};}
 void Label(string name,string text){Get<TextBlock>(name).Text=text;}
 void Refresh(){
  var chosen=songs.SelectedItem;
  IEnumerable<Track> data=db.Tracks.Values.OrderBy(t=>t.Title);
  if(page=="Liked")data=data.Where(t=>t.Liked);
  if(page=="Recent")data=data.Where(t=>t.Plays>0).OrderByDescending(t=>t.Played);
  if(page=="Popular")data=data.Where(t=>t.Plays>0).OrderByDescending(t=>t.Plays);
  if(page=="Queue")data=queue;
  var rows=data.Where(t=>t.Title.IndexOf(search.Text,StringComparison.CurrentCultureIgnoreCase)>=0).ToList();
  songs.ItemsSource=rows;
  songs.SelectedItem=chosen;
  foreach(var name in new[]{"All","Liked","Recent","Popular","Queue"}) Btn(name).Style=(Style)w.FindResource(name==page?"SidebarNavButtonActive":"SidebarNavButton");
  Label("Heading",Btn(page).Content.ToString());
  Label("Info",rows.Count+" tracks   ·   Search above   ·   Double-click to play   ·   Right-click for options");
  Get<StackPanel>("Empty").Visibility=rows.Count==0?Visibility.Visible:Visibility.Collapsed;
  Label("Hint",db.Tracks.Count==0?"Bring your music in":"No tracks here");
  Label("Help",db.Tracks.Count==0?"Drop audio files here or choose a folder.":"Try your library or change the search.");
 }
 void ToggleLike(Track t){
  if(t==null)return;
  t.Liked=!t.Liked; db.Save(t); Refresh();
  if(t==current)Btn("Like").Content=t.Liked?"♥":"♡";
 }
 void Start(Track t){
  timer.Stop(); if(audio!=null)audio.Close();
  current=t; ready=false; playing=false;
  Btn("Play").Content="\uE895"; Label("Now",t.Title); Label("Time","Opening…");
  Btn("Like").Content=t.Liked?"♥":"♡";
  seek.Value=0;
  var a=audio=new MediaPlayer();
  a.Volume=Get<Slider>("Volume").Value;
  a.MediaOpened+=delegate{
   if(a!=audio)return;
   ready=true; Toggle();
   t.Played=DateTime.UtcNow.Ticks;t.Plays++;db.Save(t);Refresh();
  };
  a.MediaEnded+=delegate{if(a==audio)Step(0);};
  a.MediaFailed+=delegate{if(a==audio)Fail();};
  if(!File.Exists(t.Path)){Fail();return;}
  a.Open(new Uri(t.Path));
 }
 void Fail(){
  timer.Stop();ready=playing=false;Btn("Play").Content="\uE72C";
  Label("Time","Missing file or unsupported format");
 }
 void Step(int direction){
  if(queue.Count==0){Selection();return;}
  int i=advance(queue.IndexOf(current),queue.Count,direction,repeat,shuffle?random.Next(queue.Count-1):-1);
  if(i>=0)Start(queue[i]);
  else {audio.Stop();timer.Stop();playing=false;Btn("Play").Content="\uE768";Update();}
 }
 void Selection(){
  var t=songs.SelectedItem as Track ?? songs.Items.OfType<Track>().FirstOrDefault();
  if(t==null)return;
  if(page!="Queue")queue=songs.Items.Cast<Track>().ToList();
  Start(t);
 }
 void Toggle(){
  if(current==null){if(queue.Count>0)Start(queue[0]);else Selection();return;}
  if(!ready){Start(current);return;}
  if(playing){audio.Pause();timer.Stop();}
  else {audio.Play();timer.Start();}
  playing=!playing;Btn("Play").Content=playing?"\uE769":"\uE768";
 }
 static string Clock(double seconds){return (int)(seconds/60)+":"+((int)seconds%60).ToString("00");}
 void Update(){
  if(!ready||!audio.NaturalDuration.HasTimeSpan)return;
  updating=true;seek.Maximum=audio.NaturalDuration.TimeSpan.TotalSeconds;
  if(!seek.IsMouseCaptureWithin)seek.Value=audio.Position.TotalSeconds;
  updating=false;Label("Time",Clock(seek.Value)+" / "+Clock(seek.Maximum));
 }
 static IEnumerable<string> Scan(string path){
  if(!Directory.Exists(path)){yield return path;yield break;}
  string[] files;
  try{
   if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)yield break;
   files=Directory.GetFileSystemEntries(path);
  }catch(UnauthorizedAccessException){yield break;}catch(IOException){yield break;}
  foreach(var child in files)foreach(var p in Scan(child))yield return p;
 }
 async void Import(string[] paths){
  var files=await Task.Run(()=>paths.SelectMany(Scan).Where(p=>File.Exists(p)&&new[]{".mp3",".wav",".m4a",".aac",".wma",".flac"}.Contains(Path.GetExtension(p).ToLowerInvariant())).ToArray());
  if(files.Length==0){MessageBox.Show("No supported files found.");return;}
  db.Import(files);page="All";search.Clear();Refresh();
 }
 void Setup(string dir){
  db=new Library(dir);
  var image=BitmapFrame.Create(Resource("logo"));
  Get<Image>("Logo").Source=image;w.Icon=image;
  search=Get<TextBox>("Search");songs=Get<ListBox>("Songs");seek=Get<Slider>("Seek");
  search.TextChanged+=delegate{Refresh();};
  foreach(var id in new[]{"All","Liked","Recent","Popular","Queue"}){
   On(id,()=>{page=id;search.Clear();Refresh();});
  }
  On("Add",()=>{var d=new Microsoft.Win32.OpenFileDialog{Multiselect=true,Filter="Music|*.mp3;*.wav;*.m4a;*.aac;*.wma;*.flac"};if(d.ShowDialog()==true)Import(d.FileNames);});
  On("Folder",()=>{using(var d=new System.Windows.Forms.FolderBrowserDialog()){
   if(d.ShowDialog()==System.Windows.Forms.DialogResult.OK)Import(new[]{d.SelectedPath});
  }});
  w.Drop+=(s,e)=>{var paths=e.Data.GetData(DataFormats.FileDrop) as string[];if(paths!=null)Import(paths);};
  songs.MouseDoubleClick+=(s,e)=>{if(ItemsControl.ContainerFromElement(songs,e.OriginalSource as DependencyObject)!=null)Selection();};
  var menu=songs.ContextMenu=new ContextMenu();
  var like=new MenuItem{Header="Toggle favorite"};
  like.Click+=delegate{ToggleLike(songs.SelectedItem as Track);};menu.Items.Add(like);
  var add=new MenuItem{Header="Add to queue"};
  add.Click+=delegate{var t=songs.SelectedItem as Track;if(t!=null&&!queue.Contains(t))queue.Add(t);Refresh();};menu.Items.Add(add);
  On("Play",Toggle);On("Prev",()=>Step(-1));On("Next",()=>Step(1));On("Like",()=>ToggleLike(current));
  On("Shuffle",()=>{shuffle=!shuffle;Btn("Shuffle").Content=shuffle?"Shuffle on":"Shuffle";});
  On("Repeat",()=>{repeat=(repeat+1)%3;Btn("Repeat").Content=new[]{"Repeat off","Repeat all","Repeat one"}[repeat];});
  int color=0;
  On("Color",()=>{w.Resources["Accent"]=new SolidColorBrush(new[]{Color.FromRgb(0,237,104),Colors.SkyBlue,Colors.Coral,Colors.White}[++color%4]);w.Resources["Brush.Accent"]=w.Resources["Accent"];Refresh();});
  double height=w.Height,width=w.Width;
  On("Mini",()=>{
   if(!w.Topmost){w.WindowState=WindowState.Normal;height=w.Height;width=w.Width;}
   w.Topmost=!w.Topmost;Get<DockPanel>("Body").Visibility=w.Topmost?Visibility.Collapsed:Visibility.Visible;
   foreach(var id in new[]{"Shuffle","Repeat","Volume"})Get<FrameworkElement>(id).Visibility=w.Topmost?Visibility.Collapsed:Visibility.Visible;
   w.MinWidth=w.Topmost?460:780;w.MinHeight=w.Topmost?185:480;w.Height=w.Topmost?185:height;w.Width=w.Topmost?470:width;
   Btn("Mini").Content=w.Topmost?"Full":"Mini";
  });
  w.PreviewKeyDown+=(s,e)=>{
   if(e.Key==Key.F&&Keyboard.Modifiers==ModifierKeys.Control){search.Focus();search.SelectAll();e.Handled=true;}
   if(search.IsKeyboardFocused)return;
   if(e.Key==Key.Space||e.Key==Key.MediaPlayPause){Toggle();e.Handled=true;}
   if(e.Key==Key.Enter&&songs.IsKeyboardFocusWithin)Selection();
   if(e.Key==Key.MediaNextTrack)Step(1);
   if(e.Key==Key.MediaPreviousTrack)Step(-1);
  };
  timer.Tick+=delegate{Update();};
  seek.ValueChanged+=delegate{if(ready&&!updating)audio.Position=TimeSpan.FromSeconds(seek.Value);};
  Get<Slider>("Volume").ValueChanged+=(s,e)=>{if(audio!=null)audio.Volume=e.NewValue;};
  w.Closed+=delegate{timer.Stop();if(audio!=null)audio.Close();db.Close();};
  Refresh();
 }
 [STAThread] static void Main(string[] args){
  var app=new Application();
  try{
   var p=new Player();
   p.Setup(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Westify"));
   if(args.Length>0)p.Import(args);
   app.Run(p.w);
  }catch(Exception e){MessageBox.Show(e.Message,"Westify");}
 }
}


