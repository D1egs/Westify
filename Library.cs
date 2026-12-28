using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.IO;

class Track {
 public string Path, Title;
 public bool Liked;
 public long Played;
 public int Plays;
 public override string ToString(){return (Liked ? "♥    " : "      ")+Title;}
}

class Library {
 [DllImport("winsqlite3")] static extern int sqlite3_open16([MarshalAs(UnmanagedType.LPWStr)]string path,out IntPtr db);
 [DllImport("winsqlite3")] static extern int sqlite3_exec(IntPtr db,byte[] sql,Row callback,IntPtr state,IntPtr error);
 [DllImport("winsqlite3")] static extern int sqlite3_close(IntPtr db);
 delegate int Row(IntPtr state,int count,IntPtr values,IntPtr names);
 IntPtr db;
 public Dictionary<string,Track> Tracks=new Dictionary<string,Track>(StringComparer.OrdinalIgnoreCase);
 void Run(string sql,Row callback=null){
  if(sqlite3_exec(db,System.Text.Encoding.UTF8.GetBytes(sql+"\0"),callback,IntPtr.Zero,IntPtr.Zero)!=0)
   throw new IOException("Cannot update the local library. Check available space and close other Westify windows.");
 }
 static string Value(IntPtr values,int i){
  var p=Marshal.ReadIntPtr(values,i*IntPtr.Size);
  int n=0; while(Marshal.ReadByte(p,n)!=0)n++;
  var bytes=new byte[n]; Marshal.Copy(p,bytes,0,n);
  return System.Text.Encoding.UTF8.GetString(bytes);
 }
 public Dictionary<string,List<Track>> Lists=new Dictionary<string,List<Track>>(StringComparer.OrdinalIgnoreCase);
 static string Quote(string s){return "'"+s.Replace("'","''")+"'";}
 public void CreateList(string name){
  Run("INSERT INTO lists VALUES("+Quote(name)+")");
  Lists.Add(name,new List<Track>());
 }
 public void RemoveList(string name){
  Run("DELETE FROM entries WHERE name="+Quote(name));
  Run("DELETE FROM lists WHERE name="+Quote(name));
  Lists.Remove(name);
 }
 public void SetMember(string name,Track t,bool add){
  if(add){
   if(Lists[name].Contains(t))return;
   Run("INSERT INTO entries VALUES("+Quote(name)+","+Quote(t.Path)+")");
   Lists[name].Add(t);
  }else{
   Run("DELETE FROM entries WHERE name="+Quote(name)+" AND path="+Quote(t.Path));
   Lists[name].Remove(t);
  }
 }
 public Library(string dir){
  Directory.CreateDirectory(dir);
  if(sqlite3_open16(Path.Combine(dir,"music.db"),out db)!=0)throw new IOException("Cannot open the local library.");
  Run("CREATE TABLE IF NOT EXISTS songs(path TEXT PRIMARY KEY, liked INTEGER, played INTEGER, plays INTEGER)");
  Run("SELECT path,liked,played,plays FROM songs",delegate(IntPtr state,int count,IntPtr values,IntPtr names){
   var p=Value(values,0);
   Tracks[p]=new Track{Path=p,Title=Path.GetFileNameWithoutExtension(p),Liked=Value(values,1)=="1",Played=long.Parse(Value(values,2)),Plays=int.Parse(Value(values,3))};
   return 0;
  });
  LoadLists();
 }
 void LoadLists(){
  Run("CREATE TABLE IF NOT EXISTS lists(name TEXT PRIMARY KEY)");
  Run("CREATE TABLE IF NOT EXISTS entries(name TEXT,path TEXT,PRIMARY KEY(name,path))");
  Run("SELECT name FROM lists ORDER BY name",(s,n,v,k)=>{Lists[Value(v,0)]=new List<Track>();return 0;});
  Run("SELECT name,path FROM entries ORDER BY rowid",(s,n,v,k)=>{
   var name=Value(v,0);Track t;
   if(Lists.ContainsKey(name)&&Tracks.TryGetValue(Value(v,1),out t))Lists[name].Add(t);
   return 0;
  });
 }
 public void Save(Track t){
  Run(string.Format("INSERT OR REPLACE INTO songs VALUES('{0}',{1},{2},{3})",t.Path.Replace("'","''"),t.Liked?1:0,t.Played,t.Plays));
  Tracks[t.Path]=t;
 }
 public void Import(IEnumerable<string> paths){
  Run("BEGIN");
  try{
   foreach(var p in paths)if(!Tracks.ContainsKey(p))Save(new Track{Path=p,Title=Path.GetFileNameWithoutExtension(p)});
  }finally{Run("COMMIT");}
 }
 public void Close(){sqlite3_close(db);}
}
