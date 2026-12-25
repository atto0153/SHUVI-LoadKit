using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Shuvi {
public static class LoadKit {
 public static string SelfTest(){
  FrameCapture.SelfTest();ThermalGuard.SelfTest();ExtraDiagnostics.SelfTest();IncidentReport.SelfTest();PowerTransition.SelfTest();BoundedQuery.SelfTest();PerfSample.SelfTest();CustomerReport.SelfTest();PortableFiles.SelfTest();Dashboard.SelfTest();
  if(ThermalReading.Valid(Double.NaN)||ThermalReading.Valid(-1)||!ThermalReading.Valid(90)||ThermalReading.Max(Double.NaN,85)!=85)throw new Exception("Thermal validation failed");
  return "PASS: PresentMon legacy header + 25 frames, frame statistics, thermal policy, disk formulas, relative stutters, slow-level absolute threshold, sustained drops, long gaps, post-load priority, active core aggregate, incident windows, bounded query recovery, bilingual customer reports, portable binary integrity, GUI language and layout, direct sensor protocol and protection, NVIDIA PCI/UUID matching, power transition and level incidents (no hardware load tests)";
 }
 [STAThread] public static void Run(string root) {
  Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
  Application.Run(new Dashboard(root));
 }
}
internal static class PortableEntry {
 [STAThread] public static int Main(string[] args){
  string root=AppDomain.CurrentDomain.BaseDirectory;
  try{
   if(args.Length==1&&args[0]=="--self-test"){File.WriteAllText(Path.Combine(root,"SelfTest-result.txt"),LoadKit.SelfTest(),new System.Text.UTF8Encoding(true));return 0;}
   if(args.Length==2&&args[0]=="--field-regression"){File.WriteAllText(Path.Combine(root,"FieldRegression-result.txt"),PowerTransition.FieldRegression(args[1]),new System.Text.UTF8Encoding(true));return 0;}
   if(!Environment.Is64BitProcess)throw new Exception("This field build requires 64-bit Windows.");
   LoadKit.Run(root);return 0;
  }catch(Exception e){
   if(args.Length==1&&args[0]=="--self-test"){try{File.WriteAllText(Path.Combine(root,"SelfTest-result.txt"),"FAIL: "+e.ToString(),new System.Text.UTF8Encoding(true));}catch{}return 1;}
   if(args.Length==2&&args[0]=="--field-regression"){try{File.WriteAllText(Path.Combine(root,"FieldRegression-result.txt"),"FAIL: "+e.ToString(),new System.Text.UTF8Encoding(true));}catch{}return 1;}
   MessageBox.Show(e.Message,"SHUVI LoadKit");return 1;
  }
 }
}
internal static class PortableFiles {
 public static bool VerifyPresentMon(string path){
  try{string expected=File.ReadAllText(Path.Combine(Path.GetDirectoryName(path),"PresentMon.sha256")).Trim();
   if(expected.Length!=64||!File.Exists(path))return false;
   using(var sha=System.Security.Cryptography.SHA256.Create())using(var f=File.OpenRead(path)){
    string actual=BitConverter.ToString(sha.ComputeHash(f)).Replace("-","");return actual.Equals(expected,StringComparison.OrdinalIgnoreCase);
   }
  }catch{return false;}
 }
 public static void SelfTest(){
  string d=Path.Combine(Path.GetTempPath(),"shuvi-integrity-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(d);
  try{string p=Path.Combine(d,"PresentMon.exe");File.WriteAllText(p,"fixture");
   string hash;using(var sha=System.Security.Cryptography.SHA256.Create())using(var f=File.OpenRead(p))hash=BitConverter.ToString(sha.ComputeHash(f)).Replace("-","");
   string manifest=Path.Combine(d,"PresentMon.sha256");File.WriteAllText(manifest,hash);
   if(!VerifyPresentMon(p))throw new Exception("Portable integrity valid fixture failed");
   File.AppendAllText(p,"modified");if(VerifyPresentMon(p))throw new Exception("Portable integrity accepted modified binary");
   File.Delete(manifest);if(VerifyPresentMon(p))throw new Exception("Portable integrity accepted missing manifest");
  }finally{Directory.Delete(d,true);}
 }
}
internal static class Native {
 [StructLayout(LayoutKind.Sequential)] public struct Mem {
  public uint length, load; public ulong total, available, pageTotal, pageAvailable, virtualTotal, virtualAvailable, extended;
 }
 [DllImport("kernel32.dll", SetLastError=true)] static extern bool GlobalMemoryStatusEx(ref Mem m);
 [DllImport("kernel32.dll", SetLastError=true)] static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
 public static Mem Memory() { Mem m=new Mem(); m.length=(uint)Marshal.SizeOf(typeof(Mem)); if(!GlobalMemoryStatusEx(ref m)) throw new System.ComponentModel.Win32Exception(); return m; }
 public static long[] Cpu() { long i,k,u; if(!GetSystemTimes(out i,out k,out u)) throw new System.ComponentModel.Win32Exception(); return new long[]{i,k,u}; }
}
internal static class LogText {
 public static string Q(string s){return "\""+(s??"").Replace("\"","\"\"")+"\"";}
 public static string N(double v){return Double.IsNaN(v)||Double.IsInfinity(v)?"":v.ToString("0.00",CultureInfo.InvariantCulture);}
 public static double Number(System.Management.ManagementObject o,string key){try{object v=o[key];return v==null?Double.NaN:Convert.ToDouble(v,CultureInfo.InvariantCulture);}catch{return Double.NaN;}}
 public static string Str(System.Management.ManagementObject o,string key){try{return Convert.ToString(o[key],CultureInfo.InvariantCulture);}catch{return "";}}
 public static System.Management.ManagementObjectSearcher Query(string query){var opts=new System.Management.EnumerationOptions();opts.Timeout=TimeSpan.FromSeconds(3);return new System.Management.ManagementObjectSearcher(@"root\cimv2",query,opts);}
}
internal sealed class CoreMap {
 public int Group,Logical,Core,Efficiency;
 [StructLayout(LayoutKind.Sequential)] struct GroupAffinity {public UIntPtr Mask;public ushort Group,R0,R1,R2;}
 [DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread();
 [DllImport("kernel32.dll",SetLastError=true)] static extern bool SetThreadGroupAffinity(IntPtr thread,ref GroupAffinity affinity,IntPtr previous);
 public static void Pin(CoreMap c){
  if(c.Logical<0||c.Logical>=IntPtr.Size*8)throw new Exception("CPU affinity mask outside process bitness");
  var a=new GroupAffinity{Group=(ushort)c.Group,Mask=new UIntPtr(1UL<<c.Logical)};
  if(!SetThreadGroupAffinity(GetCurrentThread(),ref a,IntPtr.Zero))throw new System.ComponentModel.Win32Exception();
 }
 public override string ToString(){return "G"+Group+" / LP"+Logical+" / class "+Efficiency;}
 [DllImport("kernel32.dll",SetLastError=true)] static extern bool GetSystemCpuSetInformation(IntPtr info,uint size,out uint needed,IntPtr proc,uint flags);
 public static Dictionary<string,CoreMap> Read(){
  var map=new Dictionary<string,CoreMap>();uint needed;
  GetSystemCpuSetInformation(IntPtr.Zero,0,out needed,IntPtr.Zero,0);
  if(needed==0||needed>4194304)return map;
  IntPtr buf=Marshal.AllocHGlobal((int)needed);
  try{uint got;if(!GetSystemCpuSetInformation(buf,needed,out got,IntPtr.Zero,0)||got>needed)return map;
   for(int off=0;off+8<=got;){int size=Marshal.ReadInt32(buf,off),type=Marshal.ReadInt32(buf,off+4);if(size<8||off+size>got)break;
    if(type==0&&size>=20){var c=new CoreMap{Group=(ushort)Marshal.ReadInt16(buf,off+12),Logical=Marshal.ReadByte(buf,off+14),Core=Marshal.ReadByte(buf,off+15),Efficiency=Marshal.ReadByte(buf,off+18)};map[c.Group+","+c.Logical]=c;}off+=size;
   }
  }finally{Marshal.FreeHGlobal(buf);}return map;
 }
}
internal sealed class BoundedQuery {
 readonly List<Thread> pending=new List<Thread>();
 const int MaxPending=2;
 public static void SelfTest(){
  var s=new Session{Seconds=10};var q=new BoundedQuery();object v;string status;
  using(var gate=new ManualResetEvent(false)){
   try{
    if(q.Try(s,delegate(){gate.WaitOne();return new object();},50,out v,out status)||v!=null)throw new Exception("Query timeout regression");
    object expected=new object();
    if(!q.Try(s,delegate(){return expected;},1000,out v,out status)||!Object.ReferenceEquals(v,expected))throw new Exception("Query retry regression");
    if(q.Try(s,delegate(){gate.WaitOne();return new object();},50,out v,out status))throw new Exception("Second timeout regression");
    bool launched=false;
    if(q.Try(s,delegate(){launched=true;return new object();},1000,out v,out status)||launched)throw new Exception("Pending query bound regression");
   }finally{gate.Set();foreach(var t in q.pending)t.Join(1000);}
  }
 }
 public bool Try<T>(Session s,Func<T> action,int timeoutMs,out T value,out string status) where T:class {
  value=null;status="";
  for(int i=pending.Count-1;i>=0;i--)if(!pending[i].IsAlive)pending.RemoveAt(i);
  if(!s.Live){status="Stopped";return false;}
  if(pending.Count>=MaxPending){status="Prior queries still pending (2 max); sample skipped";return false;}
  T result=null;Exception failure=null;
  var thread=new Thread(delegate(){try{result=action();}catch(Exception e){failure=e;}});thread.IsBackground=true;thread.Start();
  Stopwatch clock=Stopwatch.StartNew();
  while(s.Live&&clock.ElapsedMilliseconds<timeoutMs){
   if(thread.Join(100)){
    if(failure!=null){status=failure.Message;return false;}
    value=result;if(value==null){status="No query result";return false;}status="OK";return true;
   }
  }
  if(thread.IsAlive)pending.Add(thread);
  status=s.Live?"Query timeout; sample skipped, retrying":"Stopped";
  return false;
 }
 public static void Pause(Session s,int ms){for(int i=0;i<ms&&s.Live;i+=100)Thread.Sleep(Math.Min(100,ms-i));}
 public static void Event(StreamWriter w,string status){w.WriteLine(DateTime.Now.ToString("o")+","+Stopwatch.GetTimestamp()+","+LogText.Q(status));w.Flush();}
}
internal sealed class IOReading {
 public List<string> Lines=new List<string>();public string Paging,Error="";
 public Dictionary<string,DiskRaw> Next=new Dictionary<string,DiskRaw>();
 public double Read=Double.NaN,Write=Double.NaN,Active=Double.NaN,PageReads=Double.NaN;
}

internal sealed class DiskRaw {
 public double ReadTicks,ReadBase,WriteTicks,WriteBase,Frequency,Idle,Timestamp;
}
internal static class ExtraDiagnostics {
 public static double AvgMs(double a,double b,double ba,double bb,double f){
  double n=b-a,d=bb-ba;if(Double.IsNaN(n)||Double.IsNaN(d)||Double.IsNaN(f)||n<0||d<=0||f<=0)return Double.NaN;
  return 1000*n/f/d;
 }
 public static double Active(double a,double b,double ta,double tb){
  double n=b-a,d=tb-ta;if(Double.IsNaN(n)||Double.IsNaN(d)||n<0||d<=0)return Double.NaN;return Math.Max(0,Math.Min(100,100*(1-n/d)));
 }
 public static void SelfTest(){
  if(Math.Abs(AvgMs(1000,6000,10,15,1000000)-1)>0.0001||!Double.IsNaN(AvgMs(1,2,3,3,1000))||!Double.IsNaN(AvgMs(2,1,3,4,1000)))throw new Exception("Disk average timer regression");
  if(Math.Abs(Active(100,150,1000,1100)-50)>0.001)throw new Exception("Disk idle calculation regression");
 }
 static IOReading ReadIO(Dictionary<string,DiskRaw> previous){
  var v=new IOReading();
  try{using(var q=LogText.Query("SELECT * FROM Win32_PerfRawData_PerfDisk_PhysicalDisk"))using(var rows=q.Get()){
   foreach(System.Management.ManagementObject o in rows)using(o){
    string name=LogText.Str(o,"Name");if(name=="_Total")continue;
    var d=new DiskRaw{ReadTicks=LogText.Number(o,"AvgDisksecPerRead"),ReadBase=LogText.Number(o,"AvgDisksecPerRead_Base"),WriteTicks=LogText.Number(o,"AvgDisksecPerWrite"),WriteBase=LogText.Number(o,"AvgDisksecPerWrite_Base"),Frequency=LogText.Number(o,"Frequency_PerfTime"),Idle=LogText.Number(o,"PercentIdleTime"),Timestamp=LogText.Number(o,"PercentIdleTime_Base")};v.Next[name]=d;
    DiskRaw old;double r=Double.NaN,w=Double.NaN,a=Double.NaN;
    if(previous.TryGetValue(name,out old)){r=AvgMs(old.ReadTicks,d.ReadTicks,old.ReadBase,d.ReadBase,d.Frequency);w=AvgMs(old.WriteTicks,d.WriteTicks,old.WriteBase,d.WriteBase,d.Frequency);a=Active(old.Idle,d.Idle,old.Timestamp,d.Timestamp);}
    v.Read=Max(v.Read,r);v.Write=Max(v.Write,w);v.Active=Max(v.Active,a);
    v.Lines.Add(DateTime.Now.ToString("o")+","+Stopwatch.GetTimestamp()+","+LogText.Q(name)+","+LogText.N(r)+","+LogText.N(w)+","+LogText.N(a)+","+LogText.N(LogText.Number(o,"CurrentDiskQueueLength")));
   }
  }}catch(Exception e){v.Error="Disk: "+e.Message;}
  try{using(var q=LogText.Query("SELECT * FROM Win32_PerfFormattedData_PerfOS_Memory"))using(var rows=q.Get()){
   foreach(System.Management.ManagementObject o in rows)using(o){
    v.PageReads=LogText.Number(o,"PageReadsPersec");
    v.Paging=DateTime.Now.ToString("o")+","+Stopwatch.GetTimestamp()+","+LogText.N(v.PageReads)+","+LogText.N(LogText.Number(o,"PagesInputPersec"))+","+LogText.N(LogText.Number(o,"PageWritesPersec"))+","+LogText.N(LogText.Number(o,"PagesOutputPersec"))+","+LogText.N(LogText.Number(o,"PageFaultsPersec"))+","+LogText.N(LogText.Number(o,"CommittedBytes"))+","+LogText.N(LogText.Number(o,"CommitLimit"));break;
   }
  }}catch(Exception e){v.Error+=" Memory: "+e.Message;}
  return v;
 }
 public static void Run(Session s){
  try{using(var disk=new StreamWriter(s.BasePath+"-physical-disk.csv",false,new System.Text.UTF8Encoding(true)))
  using(var mem=new StreamWriter(s.BasePath+"-paging.csv",false,new System.Text.UTF8Encoding(true)))
  using(var events=new StreamWriter(s.BasePath+"-io-events.csv",false,new System.Text.UTF8Encoding(true))){
   disk.WriteLine("timestamp,qpc_ticks,disk,read_latency_ms,write_latency_ms,active_pct_est,queue_current");mem.WriteLine("timestamp,qpc_ticks,page_reads_sec,pages_input_sec,page_writes_sec,pages_output_sec,page_faults_total_sec,committed_bytes,commit_limit_bytes");
   events.WriteLine("timestamp,qpc_ticks,status");events.Flush();
   Dictionary<string,DiskRaw> prev=new Dictionary<string,DiskRaw>();var retry=new BoundedQuery();bool recovering=false;
   while(s.Live){
    var previous=prev;IOReading v;string status;
    if(!retry.Try(s,delegate(){return ReadIO(previous);},6500,out v,out status)){
     s.Extra=null;s.IOStatus=status;prev=new Dictionary<string,DiskRaw>();recovering=true;BoundedQuery.Event(events,status);BoundedQuery.Pause(s,1000);continue;
    }
    if(recovering){BoundedQuery.Event(events,"Recovered after skipped sample");recovering=false;}
    foreach(string line in v.Lines)disk.WriteLine(line);if(v.Paging!=null)mem.WriteLine(v.Paging);disk.Flush();mem.Flush();
    prev=v.Next;s.Extra=new ExtraSample{Stamp=Stopwatch.GetTimestamp(),Read=v.Read,Write=v.Write,Active=v.Active,PageReads=v.PageReads};
    s.IOStatus=v.Error==""?(v.Lines.Count>0&&v.Paging!=null?"OK":"Partial / no counter rows"):v.Error;
    if(s.IOStatus!="OK")BoundedQuery.Event(events,s.IOStatus);BoundedQuery.Pause(s,1000);
   }
  }}catch(Exception e){s.Extra=null;s.IOStatus=e.Message;}
 }
 static double Max(double a,double b){return Double.IsNaN(b)?a:Double.IsNaN(a)?b:Math.Max(a,b);}
 public static void Nvidia(Session s){
  try{
   string exe=ExistingNvidia.Find();
   if(exe==null){s.NvidiaStatus="NVIDIA-SMI not installed";return;}
   const string fields="index,pci.bus_id,name,pcie.link.gen.current,pcie.link.gen.max,pcie.link.width.current,pcie.link.width.max,memory.used,memory.total,utilization.gpu,temperature.gpu,power.draw,clocks.current.graphics,clocks.current.memory,pstate";
   string alias=null;
   using(var writer=new StreamWriter(s.BasePath+"-nvidia.csv",false,new System.Text.UTF8Encoding(true))){
    writer.WriteLine("timestamp,qpc_ticks,"+fields+",clocks_throttle_reasons.active,clocks_throttle_reasons.source");
    while(s.Live){
     string result;
     if(alias==null){
      // Drivers advertise different aliases; probe once, prefer the modern name.
      try{result=ExistingNvidia.Query(fields+",clocks_event_reasons.active");alias="clocks_event_reasons.active";}
      catch(Exception modern){if(modern.Message.IndexOf("timeout",StringComparison.OrdinalIgnoreCase)>=0)throw;
       try{result=ExistingNvidia.Query(fields+",clocks_throttle_reasons.active");alias="clocks_throttle_reasons.active";}
       catch(Exception legacy){if(legacy.Message.IndexOf("timeout",StringComparison.OrdinalIgnoreCase)>=0)throw;result=ExistingNvidia.Query(fields);alias="";}
      }
     }else result=ExistingNvidia.Query(fields+(alias.Length>0?","+alias:""));
     string stamp=DateTime.Now.ToString("o")+","+Stopwatch.GetTimestamp()+",";
     int rows=0;
     foreach(var line in result.Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries)){
      if(FrameCapture.CSV(line).Length!=fields.Split(',').Length+(alias.Length>0?1:0))continue;
      writer.WriteLine(stamp+line+(alias.Length>0?","+LogText.Q(alias):",,"+LogText.Q("unsupported")));rows++;
     }
     writer.Flush();s.NvidiaStatus=rows==0?"NVIDIA-SMI no valid rows":alias.Length>0?"OK":"OK (clock reasons unavailable)";
     for(int i=0;i<20&&s.Live;i++)Thread.Sleep(100);
    }
   }
  }catch(Exception e){s.NvidiaStatus=e.Message;}
 }
}
internal sealed class ExtraSample {public long Stamp;public double Read,Write,Active,PageReads;}
internal sealed class FrameBaseline {
 const int Capacity=120;
 readonly Queue<double> history=new Queue<double>();readonly List<double> sorted=new List<double>();
 public double Median {get{int n=sorted.Count;return n<20?Double.NaN:n%2==1?sorted[n/2]:(sorted[n/2-1]+sorted[n/2])/2;}}
 public void Clear(){history.Clear();sorted.Clear();}
 public void Add(double ms){int i=sorted.BinarySearch(ms);if(i<0)i=~i;sorted.Insert(i,ms);history.Enqueue(ms);if(history.Count>Capacity){double old=history.Dequeue();int pos=sorted.BinarySearch(old);if(pos>=0)sorted.RemoveAt(pos);}}
}
internal sealed class FrameDetector {
 sealed class State {public FrameBaseline Frames=new FrameBaseline();public double PostRemaining;}
 readonly Dictionary<string,State> states=new Dictionary<string,State>(StringComparer.OrdinalIgnoreCase);
 public string Classify(string chain,double ms,out double baseline,out string rule){
  bool post;return Classify(chain,ms,Double.NaN,out baseline,out rule,out post);
 }
 public string Classify(string chain,double ms,double dropMedian,out double baseline,out string rule,out bool post){
  State state;if(!states.TryGetValue(chain,out state)){state=new State();states.Add(chain,state);}
  baseline=state.Frames.Median;rule="";post=false;
  if(ms>=1000){state.PostRemaining=3000;rule=">=1000ms";return "long_gap";}
  post=state.PostRemaining>0;state.PostRemaining=Math.Max(0,state.PostRemaining-ms);
  if(!Double.IsNaN(dropMedian))baseline=dropMedian;
  bool relative=!Double.IsNaN(baseline)&&ms>=2.5*baseline&&ms-baseline>=10;
  bool absolute=ms>=50&&(Double.IsNaN(baseline)||(ms>=1.5*baseline&&ms-baseline>=10));
  state.Frames.Add(ms);
  if(relative||absolute){rule=relative&&absolute?"relative+absolute":relative?"relative":"absolute";return "stutter";}
  return "normal";
 }
}
internal sealed class DropEvent {
 public string Key,Chain,Status;public long Start,End;public double Baseline,Median,Peak;public int Windows;
}
internal sealed class DropTracker {
 readonly long freq;readonly string key,chain;
 readonly Queue<double> history=new Queue<double>();
 readonly List<double> samples=new List<double>(),slow=new List<double>();
 public readonly List<DropEvent> Events=new List<DropEvent>();
 long origin=-1,bucket=-1,start,end;double baseline;long lastQpc;
 public int EvaluatedWindows;
 public const int LevelSeconds=30;
 public DropTracker(long frequency,string k,string c){freq=frequency;key=k;chain=c;}
 static double Median(IEnumerable<double> values){
  var a=new List<double>(values);a.Sort();int n=a.Count;return n==0?Double.NaN:n%2==1?a[n/2]:(a[n/2-1]+a[n/2])/2;
 }
 void Finish(string status){
  if(slow.Count>=2){
   double peak=0;foreach(double v in slow)peak=Math.Max(peak,v);
   Events.Add(new DropEvent{Key=key,Chain=chain,Start=start,End=end,Baseline=baseline,Median=Median(slow),Peak=peak,Windows=slow.Count,Status=status});
  }else if(slow.Count==1&&status=="recovered"){Remember(slow[0]);}
  slow.Clear();
 }
 void Remember(double v){history.Enqueue(v);while(history.Count>30)history.Dequeue();}
 void Complete(){
  if(samples.Count<3){Finish("insufficient_samples");history.Clear();return;}
  double v=Median(samples);
  double prior=slow.Count>0?baseline:history.Count>=5?Median(history):Double.NaN;
  if(!Double.IsNaN(prior))EvaluatedWindows++;
  if(!Double.IsNaN(prior)&&v>=1.5*prior){
   if(slow.Count==0){start=origin+bucket*freq;baseline=prior;}
   end=origin+(bucket+1)*freq;slow.Add(v);
  }else{Finish("recovered");Remember(v);return;}
   // A slow state this long is treated as a new level (e.g. lobby -> gameplay):
   // close it separately and re-baseline so later drops stay detectable.
   if(slow.Count>=LevelSeconds){
    var level=new List<double>(slow);Finish("level_change");history.Clear();foreach(double x in level)Remember(x);
   }
 }
 public void Add(long q,double ms){
  if(ms>=1000){Finish("long_gap");history.Clear();samples.Clear();origin=bucket=-1;lastQpc=q;return;}
  if(origin<0){origin=Math.Max(0,q-Math.Max(1,(long)Math.Round(ms*freq/1000)));bucket=0;}
  if(q<lastQpc)return;
  lastQpc=q;
  long b=Math.Max(0,(q-origin-1)/freq);
  if(b>bucket){
   Complete();samples.Clear();
   if(b>bucket+1){Finish("missing_windows");history.Clear();}
   bucket=b;
  }
  samples.Add(ms);
 }
 public void EndCapture(){
  // Only complete windows have evidence of their full duration. Include an exact
  // boundary at EOF; do not assume the remaining partial second was sustained.
  if(bucket>=0&&lastQpc>=origin+(bucket+1)*freq)Complete();
  Finish("capture_end");
 }
}

internal sealed class Incident {
 public long Qpc,End;public double Ms,Baseline;public string Chain,Rule,Kind;public bool PostLoad;
}
internal static class IncidentReport {
 const int Limit=8;
 public static int Column(string[] a,string n){return FrameCapture.Column(a,n);}
 public static bool Qpc(string[] cols,int index,out long qpc){qpc=0;return index>=0&&cols.Length>index&&Int64.TryParse(cols[index],NumberStyles.Integer,CultureInfo.InvariantCulture,out qpc)&&qpc>0;}
 public static bool InWindow(long center,long sample,long freq){return Math.Abs((decimal)sample-center)<=10m*freq;}
 public static bool InIncident(Incident v,long q,long f){return (decimal)q>=v.Qpc-10m*f&&(decimal)q<=Math.Max(v.Qpc,v.End)+10m*f;}
 static int Compare(Incident a,Incident b){
  int p=a.PostLoad.CompareTo(b.PostLoad);if(p!=0)return p;
  double sa=Double.IsNaN(a.Baseline)?a.Ms:a.Ms-a.Baseline,sb=Double.IsNaN(b.Baseline)?b.Ms:b.Ms-b.Baseline;
  int c=sb.CompareTo(sa);return c!=0?c:a.Qpc.CompareTo(b.Qpc);
 }
 static bool ParseFrame(string line,int mi,int pi,int ci,int qi,out double ms,out string key,out string chain,out long q){
  var c=FrameCapture.CSV(line);ms=0;q=0;key=chain="";
  if(mi<0||c.Length<=mi||!Double.TryParse(c[mi],NumberStyles.Float,CultureInfo.InvariantCulture,out ms)||ms<=0||Double.IsNaN(ms)||Double.IsInfinity(ms))return false;
  chain=ci>=0&&ci<c.Length?c[ci]:"";key=(pi>=0&&pi<c.Length?c[pi]:"")+"/"+chain;Qpc(c,qi,out q);return true;
 }
 static DropEvent FindDrop(List<DropEvent> events,long q,double ms,long f,ref int index){
  while(index<events.Count&&(decimal)q>events[index].End+(decimal)f)index++;
  // The bounding second can straddle the transition. Only ordinary degraded
  // intervals, not arbitrary large spikes, inherit the slow baseline there.
  for(int i=index;i<events.Count&&events[i].Start-(decimal)f<=q;i++){
   var d=events[i];if(q>=d.Start&&q<=d.End)return d;
   if(q<=d.End+(decimal)f&&ms>=1.5*d.Baseline&&ms<=1.5*d.Median)return d;
  }
  return null;
 }
 static string DropRow(DropEvent d,long freq){return d.Start+","+d.End+","+LogText.N((d.End-d.Start)/(double)freq)+","+LogText.N(d.Baseline)+","+LogText.N(d.Median)+","+LogText.N(d.Peak)+","+LogText.N(1000/d.Baseline)+","+LogText.N(1000/d.Median)+","+d.Windows+","+LogText.Q(d.Status)+","+LogText.Q(d.Key)+","+LogText.Q(d.Chain);}
 static void FixtureFrames(StreamWriter w,ref long q,long f,int count,double ms,string chain){
  for(int i=0;i<count;i++){q+=Math.Max(1,(long)Math.Round(f*ms/1000));w.WriteLine("game.exe,42,"+chain+","+q+","+ms.ToString("R",CultureInfo.InvariantCulture));}
 }
 static void DropFixture(string dir,int before,int after,long f){
  string b=Path.Combine(dir,"drop-"+before+"-"+after);long q=100*f;
  using(var fixture=new StreamWriter(b+"-frames.csv")){
   fixture.WriteLine("Application,ProcessID,SwapChainAddress,QPCTime,msBetweenPresents");
   for(int i=0;i<3;i++){FixtureFrames(fixture,ref q,f,before*35,1000.0/before,"0x1");FixtureFrames(fixture,ref q,f,after*5,1000.0/after,"0x1");FixtureFrames(fixture,ref q,f,before*10,1000.0/before,"0x1");}
  }
  Write(b);string r=b+"-incidents";string[] rows=File.ReadAllLines(Path.Combine(r,"drops.csv"));
  if(rows.Length!=4||File.ReadAllLines(Path.Combine(r,"stutters.csv")).Length!=1)throw new Exception("Drop vs stutter regression: "+before+" -> "+after);
  foreach(string row in rows){if(row.StartsWith("start_qpc"))continue;var c=FrameCapture.CSV(row);double seconds=Double.Parse(c[2],CultureInfo.InvariantCulture);if(seconds<4||seconds>6||c[9]!="recovered")throw new Exception("Drop duration/recovery regression");}
 }
 public static void SelfTest(){
  if(!InWindow(10000,11000,100)||InWindow(10000,11001,100))throw new Exception("Incident window boundary");
  string dir=Path.Combine(Path.GetTempPath(),"SHUVI-selftest-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
  try{
   string b=Path.Combine(dir,"load-test");long f=Stopwatch.Frequency,q=100*f;
   File.WriteAllText(b+"-frames.csv","Application,ProcessID,SwapChainAddress,QPCTime,msBetweenPresents\r\ngame.exe,42,0x1,"+q+",75\r\ngame.exe,42,0x1,"+(q+f)+",16.7\r\ngame.exe,42,0x1,"+(q+11*f)+",16.7\r\n");
   File.WriteAllText(b+".csv","qpc_ticks,cpu_total_pct\r\n"+(q-f)+",45\r\n"+q+",80\r\n"+(q+f)+",35\r\n"+(q+11*f)+",99\r\n");
   Write(b);string root=b+"-incidents";string[] rows=File.ReadAllLines(Path.Combine(root,"incident-01","system.csv"));
   if(rows.Length!=4||File.ReadAllText(Path.Combine(root,"summary.csv")).IndexOf("cpu_total_pct,\"80\",35.00,80.00",StringComparison.Ordinal)<0)throw new Exception("Incident extraction/summary regression");
   string mix=Path.Combine(dir,"load-mixed");long tq=100*f;
   using(var fixture=new StreamWriter(mix+"-frames.csv")){
    fixture.WriteLine("Application,ProcessID,SwapChainAddress,QPCTime,msBetweenPresents");
    for(int i=0;i<119;i++){
     for(int n=0;n<120;n++){tq+=(long)(f*.0167);fixture.WriteLine("game.exe,42,0x1,"+tq+",16.7");}
     tq+=(long)(f*.08);fixture.WriteLine("game.exe,42,0x1,"+tq+",80");
     if(i%13==0&&i<117){tq+=3*f;fixture.WriteLine("game.exe,42,0x1,"+tq+",3000");}
    }
   }
   Write(mix);string mr=mix+"-incidents";
   if(File.ReadAllLines(Path.Combine(mr,"stutters.csv")).Length!=120||File.ReadAllLines(Path.Combine(mr,"long-gaps.csv")).Length!=10||File.ReadAllLines(Path.Combine(mr,"index.csv")).Length!=9)throw new Exception("Mixed loading/stutter regression");
   foreach(string entry in File.ReadAllLines(Path.Combine(mr,"index.csv"))){if(entry.Contains(",3000.00,"))throw new Exception("Long gap occupied stutter slot");}
   string high=Path.Combine(dir,"load-200fps");tq=100*f;
   using(var fixture=new StreamWriter(high+"-frames.csv")){
    fixture.WriteLine("Application,ProcessID,SwapChainAddress,QPCTime,msBetweenPresents");
    for(int i=0;i<59;i++){for(int n=0;n<394;n++){tq+=(long)(f*.005);fixture.WriteLine("game.exe,42,0x1,"+tq+",5");}tq+=(long)(f*.03);fixture.WriteLine("game.exe,42,0x1,"+tq+",30");}
   }
   Write(high);if(File.ReadAllLines(Path.Combine(high+"-incidents","stutters.csv")).Length!=60)throw new Exception("200 FPS relative spike regression");
   DropFixture(dir,144,60,f);DropFixture(dir,60,30,f);DropFixture(dir,200,60,f);
   string priority=Path.Combine(dir,"post-load-priority");tq=100*f;
   using(var fixture=new StreamWriter(priority+"-frames.csv")){
    fixture.WriteLine("Application,ProcessID,SwapChainAddress,QPCTime,msBetweenPresents");
    for(int i=0;i<9;i++){FixtureFrames(fixture,ref tq,f,5000,5,"0x1");FixtureFrames(fixture,ref tq,f,1,80,"0x1");FixtureFrames(fixture,ref tq,f,1,3000,"0x1");FixtureFrames(fixture,ref tq,f,1,80,"0x1");}
   }
   Write(priority);string pr=priority+"-incidents";string[] index=File.ReadAllLines(Path.Combine(pr,"index.csv"));
   if(index.Length!=9||File.ReadAllLines(Path.Combine(pr,"stutters.csv")).Length!=19)throw new Exception("Post-load fixture count regression");
   for(int i=1;i<index.Length;i++)if(!index[i].EndsWith(",0"))throw new Exception("Post-load priority regression");
   var postDetector=new FrameDetector();double prior;string why;bool post;
   for(int i=0;i<120;i++)postDetector.Classify("p",5,out prior,out why);
   postDetector.Classify("p",3000,out prior,out why);
   if(postDetector.Classify("p",80,Double.NaN,out prior,out why,out post)!="stutter"||!post||prior!=5)throw new Exception("Post-load baseline retention");
   string lobby=Path.Combine(dir,"lobby-game");tq=100*f;
   using(var fixture=new StreamWriter(lobby+"-frames.csv")){
    fixture.WriteLine("Application,ProcessID,SwapChainAddress,QPCTime,msBetweenPresents");
    FixtureFrames(fixture,ref tq,f,4000,5,"0x1");for(int i=0;i<2;i++){FixtureFrames(fixture,ref tq,f,60*80,1000.0/60,"0x1");FixtureFrames(fixture,ref tq,f,150,1000.0/30,"0x1");}FixtureFrames(fixture,ref tq,f,1200,1000.0/60,"0x1");
   }
   var lobbyResult=Write(lobby);if(File.ReadAllText(Path.Combine(lobby+"-incidents","index.csv")).IndexOf(",level_change,",StringComparison.Ordinal)<0||lobbyResult.LevelChanges!=1||lobbyResult.Drops!=2||lobbyResult.Stutters!=0)throw new Exception("Lobby level change masks drops regression");
   string slowCase=Path.Combine(dir,"always-slow");tq=100*f;
   using(var fixture=new StreamWriter(slowCase+"-frames.csv")){fixture.WriteLine("Application,ProcessID,SwapChainAddress,QPCTime,msBetweenPresents");FixtureFrames(fixture,ref tq,f,900,1000.0/30,"0x1");}
   var slowResult=Write(slowCase);if(Math.Abs(slowResult.AvgFps-30)>0.01||Math.Abs(slowResult.P99Ms-1000.0/30)>0.01)throw new Exception("Average FPS / P99 regression");
   string spike=Path.Combine(dir,"drop-with-spike");tq=100*f;
   using(var fixture=new StreamWriter(spike+"-frames.csv")){
    fixture.WriteLine("Application,ProcessID,SwapChainAddress,QPCTime,msBetweenPresents");
    FixtureFrames(fixture,ref tq,f,7000,5,"0x1");FixtureFrames(fixture,ref tq,f,180,1000.0/60,"0x1");FixtureFrames(fixture,ref tq,f,1,90,"0x1");FixtureFrames(fixture,ref tq,f,120,1000.0/60,"0x1");FixtureFrames(fixture,ref tq,f,2000,5,"0x1");
   }
   Write(spike);if(File.ReadAllLines(Path.Combine(spike+"-incidents","drops.csv")).Length!=2||File.ReadAllLines(Path.Combine(spike+"-incidents","stutters.csv")).Length!=2)throw new Exception("Spike inside sustained drop regression");
   var detector=new FrameDetector();double baseline;string rule;for(int n=0;n<30;n++){detector.Classify("a",5,out baseline,out rule);detector.Classify("b",33.3,out baseline,out rule);}
   if(detector.Classify("a",30,out baseline,out rule)!="stutter"||detector.Classify("b",33.3,out baseline,out rule)!="normal")throw new Exception("Swapchain isolation regression");
   var slowDetector=new FrameDetector();
   for(int n=0;n<120;n++)slowDetector.Classify("slow",52,out baseline,out rule);
   if(slowDetector.Classify("slow",62,out baseline,out rule)!="normal"||slowDetector.Classify("slow",77.9,out baseline,out rule)!="normal"||slowDetector.Classify("slow",78,out baseline,out rule)!="stutter")throw new Exception("Slow level absolute threshold regression");
   if(slowDetector.Classify("drop",62,52,out baseline,out rule,out post)!="normal"||slowDetector.Classify("drop",78,52,out baseline,out rule,out post)!="stutter")throw new Exception("Drop median absolute threshold regression");
   if(slowDetector.Classify("warmup",49.9,out baseline,out rule)!="normal"||slowDetector.Classify("warmup",50,out baseline,out rule)!="stutter")throw new Exception("Warm-up absolute fallback regression");
   if(slowDetector.Classify("delta",50,45,out baseline,out rule,out post)!="normal")throw new Exception("Absolute delta threshold regression");

  }finally{Directory.Delete(dir,true);}
 }
 public static FrameAnalysis Write(string basePath){return Write(basePath,Stopwatch.Frequency,true);}
 public static FrameAnalysis Write(string basePath,long freq,bool allowPower){
  var result=new FrameAnalysis();string frame=basePath+"-frames.csv";if(!File.Exists(frame))return result;
  string root=basePath+"-incidents";Directory.CreateDirectory(root);
  using(var w=new StreamWriter(basePath+"-analysis.txt",false,new System.Text.UTF8Encoding(true))){
   w.WriteLine("SHUVI v0.9.2 incident report — sustained drops, isolated stutters and long gaps; correlation, not diagnosis");
   w.WriteLine("Drops: 1s median >=1.5x median of prior up to 30 valid seconds (min 5); >=2 consecutive completed seconds. Baseline frozen during candidate/drop. Long gaps reset drop history. Post-gap stutters tagged for 3s and ranked after ordinary stutters.");
   w.WriteLine("Stutters: >=2.5x prior 120-frame median and >=10ms increase, or >=50ms with >=1.5x prior median and >=10ms increase; warm-up absolute fallback (>=50ms). Confirmed drops use local slow median (including ordinary degraded intervals in adjacent boundary seconds). Raw frames retained.");
   var best=new List<Incident>();var buckets=new Dictionary<long,Incident>();long total=0,spikes=0,longGaps=0,aligned=0,postCount=0,unaligned=0;int qi=-1,mi,pi,ci;
   var detector=new FrameDetector();var trackers=new Dictionary<string,DropTracker>(StringComparer.OrdinalIgnoreCase);var perStream=new Dictionary<string,List<double>>(StringComparer.OrdinalIgnoreCase);
   using(var r=new StreamReader(frame)){
    string line=r.ReadLine();if(line==null){w.WriteLine("No frame header.");return result;}
    var h=FrameCapture.CSV(line);mi=Column(h,"msBetweenPresents");ci=Column(h,"SwapChainAddress");pi=Column(h,"ProcessID");qi=Column(h,"QPCTime");if(qi<0)qi=Column(h,"CPUStartQPC");if(qi<0)qi=Column(h,"QPC");
    if(mi<0){w.WriteLine("No present interval column.");return result;}
    while((line=r.ReadLine())!=null){
     double ms;long q;string key,chain;if(!ParseFrame(line,mi,pi,ci,qi,out ms,out key,out chain,out q))continue;
     if(q<=0){unaligned++;continue;}
     DropTracker t;if(!trackers.TryGetValue(key,out t)){t=new DropTracker(freq,key,chain);trackers.Add(key,t);}t.Add(q,ms);
    }
   }
   var drops=new List<DropEvent>();var levels=new List<DropEvent>();int evaluated=0;
   using(var dfile=new StreamWriter(Path.Combine(root,"drops.csv"),false,new System.Text.UTF8Encoding(true))){
    dfile.WriteLine("start_qpc,end_qpc,duration_s,prior_median_ms,drop_median_ms,peak_second_median_ms,prior_fps_est,drop_fps_est,slow_seconds,status,stream,swapchain");
    foreach(var t in trackers.Values){t.EndCapture();evaluated+=t.EvaluatedWindows;foreach(var e in t.Events)if(e.Status=="level_change")levels.Add(e);else drops.Add(e);}
    drops.Sort(delegate(DropEvent a,DropEvent b){return a.Start.CompareTo(b.Start);});
    foreach(var d in drops)dfile.WriteLine(DropRow(d,freq));
    }
    levels.Sort(delegate(DropEvent a,DropEvent b){return a.Start.CompareTo(b.Start);});
    using(var lfile=new StreamWriter(Path.Combine(root,"level-changes.csv"),false,new System.Text.UTF8Encoding(true))){
     lfile.WriteLine("start_qpc,end_qpc,observed_s,prior_median_ms,new_median_ms,peak_second_median_ms,prior_fps_est,new_fps_est,slow_seconds,status,stream,swapchain");
     foreach(var d in levels)lfile.WriteLine(DropRow(d,freq));
   }
   var cursors=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
   using(var stutterFile=new StreamWriter(Path.Combine(root,"stutters.csv"),false,new System.Text.UTF8Encoding(true)))
   using(var gapsFile=new StreamWriter(Path.Combine(root,"long-gaps.csv"),false,new System.Text.UTF8Encoding(true)))
   using(var r=new StreamReader(frame)){
    string eventHeader="qpc_ticks,present_gap_ms,prior_median_ms,rule,swapchain,post_load,stream";stutterFile.WriteLine(eventHeader);gapsFile.WriteLine(eventHeader);r.ReadLine();string line;
    while((line=r.ReadLine())!=null){
     double ms;long q;string key,chain;if(!ParseFrame(line,mi,pi,ci,qi,out ms,out key,out chain,out q))continue;total++;
      if(ms<1000){List<double> all;if(!perStream.TryGetValue(key,out all)){all=new List<double>();perStream.Add(key,all);}all.Add(ms);}
     DropTracker t;DropEvent d=null;int pos;
     if(q>0&&trackers.TryGetValue(key,out t)){cursors.TryGetValue(key,out pos);d=FindDrop(t.Events,q,ms,freq,ref pos);cursors[key]=pos;}
     double baseline;string rule;bool post;string kind=detector.Classify(key,ms,d==null?Double.NaN:d.Median,out baseline,out rule,out post);
     if(kind=="normal")continue;
     string record=(q>0?q.ToString(CultureInfo.InvariantCulture):"")+","+LogText.N(ms)+","+LogText.N(baseline)+","+LogText.Q(rule)+","+LogText.Q(chain)+","+(post?"1":"0")+","+LogText.Q(key);
     if(kind=="long_gap"){longGaps++;gapsFile.WriteLine(record);continue;}
     spikes++;result.MaxStutter=Double.IsNaN(result.MaxStutter)?ms:Math.Max(result.MaxStutter,ms);if(post)postCount++;stutterFile.WriteLine(record);if(q<=0)continue;aligned++;
     long bucket=q/freq;Incident current;var v=new Incident{Qpc=q,End=q,Ms=ms,Baseline=baseline,Chain=chain,Rule=rule,Kind="stutter",PostLoad=post};
     if(!buckets.TryGetValue(bucket,out current)||Compare(v,current)<0)buckets[bucket]=v;
    }
   }
   w.WriteLine("Valid present intervals: "+total+" | stutters: "+spikes+" (post-load "+postCount+") | long gaps: "+longGaps+" | sustained drops: "+drops.Count+" | evaluated 1s windows: "+evaluated+" | unaligned frames: "+unaligned);
   List<double> main=null;string mainKey="";foreach(var x in perStream)if(main==null||x.Value.Count>main.Count){main=x.Value;mainKey=x.Key;}
    if(main!=null&&main.Count>0){double sum=0;foreach(double x in main)sum+=x;main.Sort();result.AvgFps=1000.0*main.Count/sum;result.MedianMs=FrameCapture.Percentile(main,.5);result.P99Ms=FrameCapture.Percentile(main,.99);}
    w.WriteLine("Most active swapchain, excluding gaps >=1000ms: average present FPS "+LogText.N(result.AvgFps)+" | median "+LogText.N(result.MedianMs)+" ms | P99 "+LogText.N(result.P99Ms)+" ms | level changes: "+levels.Count);
    result.LevelChanges=levels.Count;result.Parsed=true;result.Valid=total;result.Stutters=spikes;result.PostLoad=postCount;result.LongGaps=longGaps;result.Unaligned=unaligned;result.Drops=drops.Count;result.Evaluated=evaluated;result.HasQpc=qi>=0;
   foreach(var d in drops){double sec=(d.End-d.Start)/(double)freq;result.MaxDropSeconds=Double.IsNaN(result.MaxDropSeconds)?sec:Math.Max(result.MaxDropSeconds,sec);}
   result.PowerStatus="Timing unavailable";
   if(qi<0){w.WriteLine("Absolute QPC column missing; drops not evaluated, no reliable window alignment.");return result;}
   if(evaluated==0)w.WriteLine("Drop coverage insufficient (minimum 5 valid prior seconds required).");
   var powerEvents=new List<DropEvent>(levels);powerEvents.AddRange(drops);
   PowerTransition.Analyze(basePath,root,mainKey,freq,allowPower,powerEvents,result);
   w.WriteLine("GPU power transition: "+result.PowerStatus+" | evaluated transitions: "+result.PowerEvaluated+" | candidates: "+result.PowerEvents.Count);
   foreach(var power in result.PowerEvents)w.WriteLine("GPU power/slowdown candidate at QPC "+power.Qpc+": "+LogText.N(power.BeforePower)+" -> "+LogText.N(power.AfterPower)+" W; GPU active "+LogText.N(power.BeforeActive)+" -> "+LogText.N(power.AfterActive)+" ms; correlation only.");
   best.AddRange(buckets.Values);best.Sort(Compare);var chosen=new List<Incident>();
   foreach(var v in best){bool duplicate=false;foreach(var x in chosen)if(Math.Abs((decimal)x.Qpc-v.Qpc)<=20m*freq){duplicate=true;break;}if(!duplicate)chosen.Add(v);if(chosen.Count==Limit)break;}
   int selectedStutters=chosen.Count;
   var rankedDrops=new List<DropEvent>(drops);rankedDrops.Sort(delegate(DropEvent a,DropEvent b){int c=(b.Median/b.Baseline).CompareTo(a.Median/a.Baseline);return c!=0?c:a.Start.CompareTo(b.Start);});
   for(int i=0;i<rankedDrops.Count&&i<Limit;i++){var d=rankedDrops[i];chosen.Add(new Incident{Qpc=d.Start,End=d.End,Ms=d.Median,Baseline=d.Baseline,Chain=d.Chain,Rule="sustained_1s_median",Kind="drop"});}
   int selectedDrops=chosen.Count-selectedStutters;
   var rankedLevels=new List<DropEvent>(levels);var correlated=new HashSet<long>();foreach(var e in result.PowerEvents)if(e.Kind=="level_change")correlated.Add(e.Qpc);rankedLevels.Sort(delegate(DropEvent a,DropEvent b){int p=correlated.Contains(b.Start).CompareTo(correlated.Contains(a.Start));if(p!=0)return p;int c=(b.Median/b.Baseline).CompareTo(a.Median/a.Baseline);return c!=0?c:a.Start.CompareTo(b.Start);});
   for(int i=0;i<rankedLevels.Count&&i<Limit;i++){var d=rankedLevels[i];chosen.Add(new Incident{Qpc=d.Start,End=d.End,Ms=d.Median,Baseline=d.Baseline,Chain=d.Chain,Rule="slower_level_30s",Kind="level_change"});}
   if(chosen.Count==0)w.WriteLine("No aligned incidents under configured rules; not evidence of normal gameplay.");
   w.WriteLine("Selected "+selectedStutters+" stutter, "+selectedDrops+" drop, and "+(chosen.Count-selectedStutters-selectedDrops)+" level-change incidents; 10s before/after (full observed interval included); raw samples are approximate.");
   using(var index=new StreamWriter(Path.Combine(root,"index.csv"),false,new System.Text.UTF8Encoding(true))){
    index.WriteLine("incident,qpc_ticks,present_gap_ms,swapchain,prior_median_ms,rule,kind,end_qpc,duration_s,post_load");
    for(int i=0;i<chosen.Count;i++){var v=chosen[i];string dir=Path.Combine(root,"incident-"+(i+1).ToString("D2"));Directory.CreateDirectory(dir);index.WriteLine((i+1)+","+v.Qpc+","+LogText.N(v.Ms)+","+LogText.Q(v.Chain)+","+LogText.N(v.Baseline)+","+LogText.Q(v.Rule)+","+v.Kind+","+v.End+","+LogText.N((v.End-v.Qpc)/(double)freq)+","+(v.PostLoad?"1":"0"));w.WriteLine("Incident "+(i+1)+": "+v.Kind+" "+LogText.N(v.Ms)+" ms; QPC "+v.Qpc);}
   }
   string[] suffixes={".csv","-cores.csv","-gpu-engines.csv","-physical-disk.csv","-paging.csv","-nvidia.csv","-sensors.csv","-counter-events.csv","-io-events.csv","-frames.csv"};
   foreach(string suffix in suffixes){string input=basePath+suffix;if(!File.Exists(input))continue;
    try{using(var r=new StreamReader(input)){string header=r.ReadLine();if(header==null)continue;var h=FrameCapture.CSV(header);int qcol=Column(h,suffix=="-frames.csv"?"QPCTime":"qpc_ticks");if(qcol<0&&suffix=="-frames.csv")qcol=qi;if(qcol<0)continue;
     var outputs=new List<StreamWriter>();try{for(int i=0;i<chosen.Count;i++){var o=new StreamWriter(Path.Combine(root,"incident-"+(i+1).ToString("D2"),suffix==".csv"?"system.csv":suffix.TrimStart('-')),false,new System.Text.UTF8Encoding(true));outputs.Add(o);o.WriteLine(header);}
      string line;while((line=r.ReadLine())!=null){long q;if(!Qpc(FrameCapture.CSV(line),qcol,out q))continue;for(int i=0;i<chosen.Count;i++)if(InIncident(chosen[i],q,freq))outputs[i].WriteLine(line);}
     }finally{foreach(var o in outputs)o.Dispose();}
    }}catch(Exception e){w.WriteLine("Partial extraction "+suffix+": "+e.Message);}
   }
   string[] metrics={"cpu_total_pct","core_max_pct","fast_class_max_pct","efficient_class_max_pct","gpu_busiest_engine_pct","game_gpu_busiest_engine_pct","cpu_temp_c","gpu_temp_c","disk_read_max_ms","disk_write_max_ms","disk_active_max_pct","page_reads_sec","windows_counter_age_ms","fast_class_active_reported_mhz_min","fast_class_active_reported_mhz_max","efficient_class_active_reported_mhz_min","efficient_class_active_reported_mhz_max","fast_class_active_performance_pct_min","fast_class_active_performance_pct_max","efficient_class_active_performance_pct_min","efficient_class_active_performance_pct_max","fast_class_active_logical_count","efficient_class_active_logical_count","logical_cpu_dpc_pct_max","logical_cpu_interrupt_pct_max"};
   using(var summary=new StreamWriter(Path.Combine(root,"summary.csv"),false,new System.Text.UTF8Encoding(true))){
    summary.WriteLine("incident,present_gap_ms,nearest_system_offset_ms,metric,nearest_value,window_min,window_max,kind");
    for(int i=0;i<chosen.Count;i++){
     string file=Path.Combine(root,"incident-"+(i+1).ToString("D2"),"system.csv");if(!File.Exists(file))continue;
     using(var reader=new StreamReader(file)){string head=reader.ReadLine();if(head==null)continue;string[] h=FrameCapture.CSV(head);int qcol=Column(h,"qpc_ticks");var ids=new int[metrics.Length];var mins=new double[metrics.Length];var maxs=new double[metrics.Length];for(int j=0;j<ids.Length;j++){ids[j]=Column(h,metrics[j]);mins[j]=maxs[j]=Double.NaN;}
      string[] nearest=null;decimal distance=Decimal.MaxValue;long nearestQpc=0;string line;
      while((line=reader.ReadLine())!=null){var cols=FrameCapture.CSV(line);long q;if(!Qpc(cols,qcol,out q))continue;decimal d=Math.Abs((decimal)q-chosen[i].Qpc);if(d<distance){nearest=cols;distance=d;nearestQpc=q;}
       for(int j=0;j<ids.Length;j++){int k=ids[j];double x;if(k<0||k>=cols.Length||!Double.TryParse(cols[k],NumberStyles.Float,CultureInfo.InvariantCulture,out x)||Double.IsNaN(x)||Double.IsInfinity(x))continue;mins[j]=Double.IsNaN(mins[j])?x:Math.Min(mins[j],x);maxs[j]=Double.IsNaN(maxs[j])?x:Math.Max(maxs[j],x);}
      }
      for(int j=0;j<ids.Length;j++){string n=nearest!=null&&ids[j]>=0&&ids[j]<nearest.Length?nearest[ids[j]]:"";summary.WriteLine((i+1)+","+LogText.N(chosen[i].Ms)+","+(nearest==null?"":LogText.N((nearestQpc-chosen[i].Qpc)*1000.0/freq))+","+metrics[j]+","+LogText.Q(n)+","+LogText.N(mins[j])+","+LogText.N(maxs[j])+","+chosen[i].Kind);}
     }
    }
   }
  }
  return result;
 }
}

internal sealed class PowerEvent {
 public long Qpc;public double Seconds,BeforePower,AfterPower,BeforeActive,AfterActive,BeforeUtil,AfterUtil;
 public string Kind,BeforeReasons,AfterReasons;
}
internal static class PowerTransition {
 sealed class Gpu {public long Qpc;public double Power,Util;public string Reasons,Device;}
 sealed class Frame {public long Qpc;public double Active,Interval;}
 const double MinUtil=80, MaxUtilLoss=10, MaxPowerRatio=.5, MinActiveRatio=2;
 static string Field(string[] row,int col){return col>=0&&col<row.Length?row[col].Trim():"";}
 static bool Number(string[] row,int col,out double value){return Double.TryParse(Field(row,col),NumberStyles.Float,CultureInfo.InvariantCulture,out value)&&!Double.IsNaN(value)&&!Double.IsInfinity(value);}
 static double Median(List<double> a){a.Sort();return a.Count%2==0?(a[a.Count/2-1]+a[a.Count/2])/2:a[a.Count/2];}
 static bool InRange(long q,long lo,long hi){return q>=lo&&q<hi;}
 static List<Gpu> Window(List<Gpu> a,long lo,long hi){var r=new List<Gpu>();foreach(var x in a)if(InRange(x.Qpc,lo,hi))r.Add(x);return r;}
 static bool Coverage(List<Gpu> a,long lo,long hi,long f){
  if(a.Count<3||a[0].Qpc-lo>4.0*f||hi-a[a.Count-1].Qpc>4.0*f)return false;
  for(int i=1;i<a.Count;i++)if(a[i].Qpc-a[i-1].Qpc>4.0*f)return false;
  return true;
 }
 static List<double> Active(List<Frame> a,long lo,long hi){var r=new List<double>();foreach(var x in a)if(InRange(x.Qpc,lo,hi)&&x.Interval<1000)r.Add(x.Active);return r;}
 static double GpuMedian(List<Gpu> a,bool power){var v=new List<double>();foreach(var x in a)v.Add(power?x.Power:x.Util);return Median(v);}
 static string Reasons(List<Gpu> a){var set=new SortedSet<string>(StringComparer.Ordinal);foreach(var x in a)if(!String.IsNullOrEmpty(x.Reasons)&&x.Reasons!="N/A"&&x.Reasons!="[N/A]"&&x.Reasons!="[Not Supported]")set.Add(x.Reasons);return String.Join(" | ",new List<string>(set).ToArray());}
 static bool Match(PowerEvent e){return e.BeforeUtil>=MinUtil&&e.AfterUtil>=MinUtil&&e.AfterUtil>=e.BeforeUtil-MaxUtilLoss&&e.BeforePower>0&&e.AfterPower<=e.BeforePower*MaxPowerRatio&&e.BeforeActive>0&&e.AfterActive>=e.BeforeActive*MinActiveRatio;}
 public static string StatusText(string status,bool ko){
  if(!ko)return status;
  switch(status){case "Evaluated":return "평가 완료";case "No eligible transitions":return "평가 가능한 변화 없음";case "Insufficient aligned samples":return "시간 일치 표본 부족";case "NVIDIA telemetry missing":return "NVIDIA 상세 기록 없음";case "Multiple or unidentified NVIDIA devices":return "GPU 식별 불가 또는 여러 NVIDIA 장치";case "Synthetic load active":return "인위적 부하 동시 실행 — 평가 제외";case "GPU-active or telemetry columns missing":return "GPU 처리 시간 또는 상세 기록 열 없음";case "Telemetry incomplete":return "상세 기록 자료 부족";case "Timing unavailable":return "시간 자료 없음";default:return "평가하지 않음";}
 }
 public static void Analyze(string path,string root,string main,long freq,bool allowed,List<DropEvent> transitions,FrameAnalysis result){
  // The observed shape is not proof of a power cap, power supply problem, or defective GPU.
  // Compare completed sustained/level transitions on the primary swapchain only.
  using(var csv=new StreamWriter(Path.Combine(root,"gpu-power-events.csv"),false,new System.Text.UTF8Encoding(true))){
   csv.WriteLine("qpc_ticks,seconds_from_first_frame,kind,power_before_w,power_after_w,gpu_active_before_ms,gpu_active_after_ms,util_before_pct,util_after_pct,clock_reasons_before,clock_reasons_after");
   if(!allowed){result.PowerStatus="Synthetic load active";return;}
   if(!File.Exists(path+"-nvidia.csv")){result.PowerStatus="NVIDIA telemetry missing";return;}
   var gpu=new List<Gpu>();var devices=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   using(var r=new StreamReader(path+"-nvidia.csv")){
    string line=r.ReadLine();if(line==null){result.PowerStatus="Telemetry incomplete";return;}var h=FrameCapture.CSV(line);
    int q=IncidentReport.Column(h,"qpc_ticks"),p=IncidentReport.Column(h,"power.draw"),u=IncidentReport.Column(h,"utilization.gpu"),bus=IncidentReport.Column(h,"pci.bus_id"),reason=IncidentReport.Column(h,"clocks_throttle_reasons.active");
    if(reason<0)reason=IncidentReport.Column(h,"clocks_event_reasons.active");
    if(q<0||p<0||u<0||bus<0){result.PowerStatus="GPU-active or telemetry columns missing";return;}
    while((line=r.ReadLine())!=null){
     var c=FrameCapture.CSV(line);string device=Field(c,bus);long tick;double power,util;
     // Count identity even for rows with missing metrics, to avoid ambiguous correlations.
     if(device.Length==0||device=="N/A"||device=="[N/A]"){result.PowerStatus="Multiple or unidentified NVIDIA devices";return;}devices.Add(device);
     if(!IncidentReport.Qpc(c,q,out tick)||!Number(c,p,out power)||!Number(c,u,out util)||power<=0||util<0||util>100)continue;
     gpu.Add(new Gpu{Qpc=tick,Power=power,Util=util,Reasons=Field(c,reason),Device=device});
    }
   }
   if(devices.Count>1){result.PowerStatus="Multiple or unidentified NVIDIA devices";return;}
   if(devices.Count==0||gpu.Count<6){result.PowerStatus="Telemetry incomplete";return;}
   gpu.Sort(delegate(Gpu a,Gpu b){return a.Qpc.CompareTo(b.Qpc);});
   // Duplicate samples do not constitute additional temporal coverage.
   for(int i=gpu.Count-1;i>0;i--)if(gpu[i].Qpc==gpu[i-1].Qpc)gpu.RemoveAt(i);
   var frames=new List<Frame>();long first=Int64.MaxValue;
   using(var r=new StreamReader(path+"-frames.csv")){
    string line=r.ReadLine();if(line==null){result.PowerStatus="Timing unavailable";return;}var h=FrameCapture.CSV(line);
    int q=IncidentReport.Column(h,"QPCTime");if(q<0)q=IncidentReport.Column(h,"CPUStartQPC");if(q<0)q=IncidentReport.Column(h,"QPC");
    int pi=IncidentReport.Column(h,"ProcessID"),ci=IncidentReport.Column(h,"SwapChainAddress"),ai=IncidentReport.Column(h,"msGPUActive"),mi=IncidentReport.Column(h,"msBetweenPresents");
    if(q<0||ai<0||mi<0){result.PowerStatus="GPU-active or telemetry columns missing";return;}
    while((line=r.ReadLine())!=null){var c=FrameCapture.CSV(line);long tick;double active,ms;
     if(Field(c,pi)+"/"+Field(c,ci)!=main||!IncidentReport.Qpc(c,q,out tick))continue;
     first=Math.Min(first,tick);
     if(!Number(c,ai,out active)||active<=0||!Number(c,mi,out ms)||ms<=0)continue;
     frames.Add(new Frame{Qpc=tick,Active=active,Interval=ms});
    }
   }
   result.PowerStatus="No eligible transitions";
   foreach(var d in transitions){
    if(d.Key!=main)continue;
    result.PowerStatus="Insufficient aligned samples";
    // 10 seconds on either side, excluding the boundary second. The post
    // window must be within the observed event; short events cannot be scored.
    long preLo=d.Start-10*freq,preHi=d.Start-freq,postLo=d.Start+2*freq,postHi=Math.Min(d.End,d.Start+12*freq);
    if(postHi-postLo<6*freq)continue;
    var pre=Window(gpu,preLo,preHi);var post=Window(gpu,postLo,postHi);
    if(!Coverage(pre,preLo,preHi,freq)||!Coverage(post,postLo,postHi,freq))continue;
    var fa=Active(frames,preLo,preHi);var fb=Active(frames,postLo,postHi);
    if(fa.Count<20||fb.Count<20)continue;
    result.PowerEvaluated++;
    var e=new PowerEvent{Qpc=d.Start,Seconds=(d.Start-first)/(double)freq,Kind=d.Status=="level_change"?"level_change":"drop",BeforePower=GpuMedian(pre,true),AfterPower=GpuMedian(post,true),BeforeUtil=GpuMedian(pre,false),AfterUtil=GpuMedian(post,false),BeforeActive=Median(fa),AfterActive=Median(fb),BeforeReasons=Reasons(pre),AfterReasons=Reasons(post)};
    if(!Match(e))continue;
    result.PowerEvents.Add(e);
    csv.WriteLine(e.Qpc+","+LogText.N(e.Seconds)+","+e.Kind+","+LogText.N(e.BeforePower)+","+LogText.N(e.AfterPower)+","+LogText.N(e.BeforeActive)+","+LogText.N(e.AfterActive)+","+LogText.N(e.BeforeUtil)+","+LogText.N(e.AfterUtil)+","+LogText.Q(e.BeforeReasons)+","+LogText.Q(e.AfterReasons));
   }
   if(result.PowerEvaluated>0)result.PowerStatus="Evaluated";
  }
 }
 public static void SelfTest(){
  var e=new PowerEvent{BeforePower=130,AfterPower=45,BeforeActive=6,AfterActive=54,BeforeUtil=96,AfterUtil=100};
  if(!Match(e))throw new Exception("Power transition positive rule");
  e.AfterUtil=40;if(Match(e))throw new Exception("Idle power drop false positive");e.AfterUtil=100;e.AfterActive=6;if(Match(e))throw new Exception("Power-only false positive");e.AfterActive=54;e.AfterPower=70;if(Match(e))throw new Exception("GPU-active-only false positive");
  e.AfterPower=65;e.AfterActive=12;if(!Match(e))throw new Exception("Power/active exact threshold");
  // Coverage guards against sparse samples and missing timestamps.
  var a=new List<Gpu>{new Gpu{Qpc=1},new Gpu{Qpc=3},new Gpu{Qpc=9}};
  if(Coverage(a,0,10,1))throw new Exception("Sparse telemetry accepted");
 }
 public static string FieldRegression(string fixture){
  string dir=Path.Combine(Path.GetTempPath(),"SHUVI-field-regression-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
  try{
   string b=Path.Combine(dir,"case");
   foreach(string suffix in new[]{"-frames.csv","-nvidia.csv"})File.Copy(fixture+suffix,b+suffix);
   var r=IncidentReport.Write(b,10000000,true);
   bool found=false;foreach(var x in r.PowerEvents)if(x.Seconds>=72&&x.Seconds<=76&&x.Kind=="level_change")found=true;
   if(!found||r.LevelChanges<1||File.ReadAllText(Path.Combine(b+"-incidents","index.csv")).IndexOf(",level_change,",StringComparison.Ordinal)<0)throw new Exception("74s field regression: level and power event not detected");
   if(r.Stutters!=330||r.LongGaps!=2)throw new Exception("74s field stutter regression: expected 330 candidates and 2 gaps, got "+r.Stutters+" and "+r.LongGaps);
   // Re-run the same frames with stable power: no power candidate may remain.
   string flat=Path.Combine(dir,"flat");File.Copy(b+"-frames.csv",flat+"-frames.csv");
   using(var reader=new StreamReader(b+"-nvidia.csv"))using(var w=new StreamWriter(flat+"-nvidia.csv")){
    w.WriteLine(reader.ReadLine());string line;while((line=reader.ReadLine())!=null){var c=FrameCapture.CSV(line);c[2]="130";w.WriteLine(String.Join(",",c));}
   }
   var negative=IncidentReport.Write(flat,10000000,true);
   if(negative.PowerEvaluated==0||negative.PowerEvents.Count!=0)throw new Exception("Stable-power negative regression failed");
   var combined=IncidentReport.Write(b,10000000,false);
   if(combined.PowerEvents.Count!=0||combined.PowerStatus!="Synthetic load active")throw new Exception("Combined load must not trigger power correlation");
   return "PASS: anonymized 74s field level and power transition; 330 stutter candidates, 2 long gaps; stable-power and synthetic-load negative cases";
  }finally{Directory.Delete(dir,true);}
 }
}

internal sealed class FrameAnalysis {
 public long Valid,Stutters,PostLoad,LongGaps,Unaligned;
 public int Drops,Evaluated,LevelChanges;public double AvgFps=Double.NaN,MedianMs=Double.NaN,P99Ms=Double.NaN,MaxStutter=Double.NaN,MaxDropSeconds=Double.NaN;
 public bool Parsed,HasQpc;
 public string PowerStatus="Not evaluated";public int PowerEvaluated;public readonly List<PowerEvent> PowerEvents=new List<PowerEvent>();
}
internal sealed class ReportMetric {
 public int Count;public double Min=Double.NaN,Max=Double.NaN;
 public void Add(double value){if(Double.IsNaN(value)||Double.IsInfinity(value)||value<0)return;Count++;Min=Count==1?value:Math.Min(Min,value);Max=Count==1?value:Math.Max(Max,value);}
}
internal sealed class ReportStats {
 public readonly Dictionary<string,ReportMetric> Values=new Dictionary<string,ReportMetric>();
 public bool Readable;public int Rows;
 public ReportMetric Get(string key){ReportMetric m;if(!Values.TryGetValue(key,out m)){m=new ReportMetric();Values[key]=m;}return m;}
 public static ReportStats Read(string path){
  var result=new ReportStats();string[] keys={"cpu_total_pct","core_max_pct","gpu_busiest_engine_pct","available_ram_mib","cpu_temp_c","gpu_temp_c","disk_read_max_ms","disk_write_max_ms"};
  try{using(var r=new StreamReader(path)){
   string head=r.ReadLine();if(head==null)return result;var h=FrameCapture.CSV(head);int phase=IncidentReport.Column(h,"phase");var ids=new int[keys.Length];
   for(int i=0;i<keys.Length;i++)ids[i]=IncidentReport.Column(h,keys[i]);
   string line;while((line=r.ReadLine())!=null){
    var c=FrameCapture.CSV(line);if(c.Length!=h.Length)continue;
    if(phase>=0&&c[phase]=="STOP")continue;
    result.Rows++;
    for(int i=0;i<ids.Length;i++){int id=ids[i];double value;if(id>=0&&Double.TryParse(c[id],NumberStyles.Float,CultureInfo.InvariantCulture,out value))result.Get(keys[i]).Add(value);}
   }
   result.Readable=true;
  }}catch(IOException){}catch(UnauthorizedAccessException){}
  return result;
 }
}
internal static class CustomerReport {
 static string T(bool ko,string korean,string english){return ko?korean:english;}
 static string Esc(string s){return (s??"").Replace("&","&amp;").Replace("<","&lt;").Replace(">","&gt;").Replace("\"","&quot;").Replace("'","&#39;");}
 static string N(double v){return v.ToString("0.0",CultureInfo.InvariantCulture);}
 static string Count(long n){return n.ToString(CultureInfo.InvariantCulture);}
 static string Metric(bool ko,ReportMetric m,bool min,string unit){
  return m.Count==0?T(ko,"측정 자료 없음","No measurement"):N(min?m.Min:m.Max)+" "+unit+" ("+T(ko,"표본 ","samples: ")+Count(m.Count)+")";
 }
 static void Row(System.Text.StringBuilder b,string label,string value){b.Append("<tr><th scope=\"row\">").Append(Esc(label)).Append("</th><td>").Append(Esc(value)).Append("</td></tr>");}
 static void Card(System.Text.StringBuilder b,string title,string status,string css,string explanation,Action rows){
  b.Append("<section><div class=\"section-head\"><h2>").Append(Esc(title)).Append("</h2><span class=\"").Append(css).Append("\">").Append(Esc(status)).Append("</span></div><p>").Append(Esc(explanation)).Append("</p><table>");rows();b.Append("</table></section>");
 }
 public static string Render(Session s,FrameAnalysis frames,ReportStats data,bool ko,bool completed,double elapsed){
  var b=new System.Text.StringBuilder();
  string observed=T(ko,"측정됨","Measured"),missing=T(ko,"미측정 / 자료 부족","Not measured / insufficient data"),attention=T(ko,"확인 필요","Review needed"),notRun=T(ko,"부하 시험 미실행","Stress test not run");
  bool frameOk=frames!=null&&frames.Parsed&&frames.Valid>0;
  bool dropOk=frameOk&&frames.HasQpc&&frames.Evaluated>0;
  bool captureComplete=s.Capture&&s.Frames!=null&&s.Frames.Status.StartsWith("Capture complete",StringComparison.Ordinal);
  bool anomaly=frameOk&&(frames.Stutters>0||frames.Drops>0||frames.LevelChanges>0||frames.PowerEvents.Count>0);
  bool frameLimited=s.Capture&&(!frameOk||!dropOk||!captureComplete||(frames!=null&&frames.Unaligned>0));
  bool error=s.Failed||s.RamErrors>0||s.VramErrors>0||s.ThermalLimitReached||s.WheaSessionCount>0;
  string title=T(ko,"PC 진단 결과","PC diagnostic report");
  b.Append("<!doctype html><html lang=\"").Append(ko?"ko":"en").Append("\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><meta name=\"color-scheme\" content=\"light\"><title>").Append(Esc(title)).Append("</title><style>");
  b.Append("*{box-sizing:border-box}body{margin:0;background:#f2f4f8;color:#202735;font:16px/1.65 'Segoe UI','Malgun Gothic',Arial,sans-serif}main{max-width:1000px;margin:auto;padding:28px 20px 48px}header{display:flex;align-items:center;justify-content:space-between;gap:12px;flex-wrap:wrap;border-bottom:1px solid #d8dee8;padding-bottom:14px}.brand{font-weight:750;letter-spacing:.04em;color:#4c398f}a{color:#4c398f;text-decoration:underline}h1{font-size:2rem;line-height:1.25;margin:24px 0 8px}h2{font-size:1.15rem;margin:0;line-height:1.4}p{margin:10px 0 14px}.hero,section{border:1px solid #d8dee8;border-radius:12px;background:white;padding:20px;margin:14px 0;break-inside:avoid}.hero{border-left:5px solid #6e58b8}.hero.warn{border-left-color:#b45309}.hero strong{font-size:1.25rem}.section-head{display:flex;justify-content:space-between;align-items:center;gap:10px;flex-wrap:wrap}.tag,.warn-tag,.na{font-size:.82rem;font-weight:650;border-radius:5px;padding:3px 9px}.tag{background:#eae6f7;color:#4c398f}.warn-tag{background:#fff0d3;color:#854500}.na{background:#edf0f4;color:#475569}table{width:100%;border-collapse:collapse;table-layout:fixed}th,td{text-align:left;vertical-align:top;overflow-wrap:anywhere;padding:9px 0;border-top:1px solid #e7eaf0}th{font-weight:500;color:#414b5b;width:48%;padding-right:12px}td{font-variant-numeric:tabular-nums}footer{color:#475569;font-size:.9rem}ul{margin:8px 0;padding-left:24px}@media(min-width:760px){.grid{display:grid;grid-template-columns:1fr 1fr;gap:14px}.grid section{margin:0}}@media print{body{background:white}main{max-width:none;padding:0}header a{display:none}section,.hero{box-shadow:none} .grid{display:block} .grid section{margin:12px 0}}");
  b.Append("</style></head><body><main><header><div class=\"brand\">SHUVI / LoadKit v0.9.2</div><nav><a lang=\"").Append(ko?"en":"ko").Append("\" href=\"").Append(Esc(Path.GetFileName(s.BasePath)+(ko?"-report-en.html":"-report-ko.html"))).Append("\">").Append(ko?"English":"한국어").Append("</a></nav></header><h1>").Append(Esc(title)).Append("</h1><p>").Append(Esc(T(ko,"측정 시작: ","Started: ")+s.StartTime.ToString("yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture)+" · "+T(ko,"측정 종료까지 경과: ","Elapsed until recording ended: ")+N(elapsed)+" s")).Append("</p>");
  string headline=error?T(ko,"점검이 필요한 기록이 있습니다","Records require review"):anomaly?T(ko,"게임 프레임 지연이 감지되었습니다","Game frame delays detected"):T(ko,"측정 결과를 확인하세요","Review the recorded measurements");
  b.Append("<div class=\"hero").Append(error||anomaly?" warn":"").Append("\"><strong>").Append(Esc(headline)).Append("</strong><p>").Append(Esc(s.Failed?T(ko,"시험이 오류 또는 안전 조건으로 중단되었습니다. 전문가 로그에서 상세 원인을 확인하세요.","The test stopped due to an error or safety condition. Check the technical logs for details."):completed?T(ko,"설정 시간에 도달했습니다. 시험 완료는 PC 정상 판정을 의미하지 않습니다.","The requested duration was reached. Completion does not certify hardware health."):T(ko,"설정 시간 전에 기록이 종료되었습니다. 결과는 기록된 구간에 한정됩니다.","Recording ended before the requested duration. Results cover only the recorded period."))).Append("</p><p>").Append(Esc(T(ko,"이 보고서는 관찰된 현상을 요약합니다. 부품 고장이나 인과관계를 자동 확정하지 않습니다.","This report summarizes observations. It does not diagnose failed hardware or establish causation."))).Append("</p></div>");
  Card(b,T(ko,"게임 화면 끊김","Game frame delays"),!s.Capture?T(ko,"미실행","Not run"):anomaly?attention:frameLimited?missing:observed,anomaly?"warn-tag":!s.Capture||frameLimited?"na":"tag",
   T(ko,"프레임 제출 간격을 분석합니다. 실제 모니터 표시 FPS와는 다를 수 있습니다. 장시간 공백은 로딩, 알트탭 등 원인을 구분할 수 없습니다.","Analyzes frame submission intervals, not necessarily display FPS. Long gaps may reflect loading, switching apps or other causes."),delegate(){
    Row(b,T(ko,"유효 프레임 간격","Valid frame intervals"),frameOk?Count(frames.Valid):missing);
    Row(b,T(ko,"평균 프레임 (1초 이상 공백 제외)","Average FPS (gaps of 1 s or more excluded)"),frameOk&&!Double.IsNaN(frames.AvgFps)?N(frames.AvgFps)+" FPS":missing);
    Row(b,T(ko,"P99 프레임 간격 (느린 쪽 1% 경계)","P99 frame interval (slowest 1% boundary)"),frameOk&&!Double.IsNaN(frames.P99Ms)?N(frames.P99Ms)+" ms":missing);
    Row(b,T(ko,"순간 끊김 후보","Brief stutter candidates"),frameOk?Count(frames.Stutters):missing);
    Row(b,T(ko,"공백 직후 끊김 후보 (위 건수에 포함)","Post-gap candidates (included above)"),frameOk?Count(frames.PostLoad):missing);
    Row(b,T(ko,"지속 프레임 하락 구간","Sustained frame-drop intervals"),dropOk?Count(frames.Drops):missing);
    Row(b,T(ko,"30초 이상 이어진 프레임 수준 변화 (화면 전환 또는 장기 저하)","Slower level lasting 30 s or more (scene change or prolonged slowdown)"),dropOk?Count(frames.LevelChanges):missing);
    Row(b,T(ko,"장시간 공백 (1초 이상)","Long gaps (at least 1 second)"),frameOk?Count(frames.LongGaps):missing);
    Row(b,T(ko,"최장 지속 하락 (완성 구간 기준)","Longest detected drop (completed windows)"),dropOk&&frames.Drops>0?N(frames.MaxDropSeconds)+" s":missing);
    Row(b,T(ko,"하락 평가 가능 1초 구간 수","Evaluated one-second windows"),dropOk?Count(frames.Evaluated):missing);
    Row(b,T(ko,"시간 정보 누락 프레임","Intervals missing timing"),frameOk?Count(frames.Unaligned):missing);
    Row(b,T(ko,"프레임 수집 상태","Frame capture status"),!s.Capture?T(ko,"미실행","Not run"):captureComplete?T(ko,"수집기 정상 종료","Collector finished"):T(ko,"부분 기록 또는 수집 실패 가능","Partial capture or capture failure"));
   });
  if(frameOk){
   bool candidate=frames.PowerEvents.Count>0;
   Card(b,T(ko,"GPU 전력과 성능 변화","GPU power and performance changes"),candidate?attention:frames.PowerEvaluated>0?observed:missing,candidate?"warn-tag":frames.PowerEvaluated>0?"tag":"na",
    T(ko,"전력 감소와 GPU 처리 시간 증가가 동시에 관찰된 후보입니다. 원인이나 불량 부품을 확정하지 않습니다. 단일 NVIDIA GPU 기록과 게임 단독 측정에서만 평가하며 실제 렌더링 어댑터 일치는 보장하지 않습니다.","Candidates reflect coincident power reduction and longer GPU-active time, not a cause or component diagnosis. Evaluated only for game-only captures with one NVIDIA GPU; render-adapter identity is not guaranteed."),delegate(){
    Row(b,T(ko,"평가 가능 변화 구간","Evaluated transitions"),Count(frames.PowerEvaluated));
    Row(b,T(ko,"전력 급락 동시 발생 후보","Coincident power-drop candidates"),frames.PowerEvaluated>0?Count(frames.PowerEvents.Count):missing);
    Row(b,T(ko,"분석 상태","Analysis status"),PowerTransition.StatusText(frames.PowerStatus,ko));
    foreach(var e in frames.PowerEvents){
     Row(b,T(ko,"발생 시점 (첫 프레임 기준)","Event time (relative to first frame)"),N(e.Seconds)+" s");
     Row(b,T(ko,"전력 중앙값 (전 → 후)","Power median (before → after)"),N(e.BeforePower)+" → "+N(e.AfterPower)+" W");
     Row(b,T(ko,"GPU 처리 시간 중앙값 (전 → 후)","GPU-active median (before → after)"),N(e.BeforeActive)+" → "+N(e.AfterActive)+" ms");
     Row(b,T(ko,"GPU 사용률 중앙값 (전 → 후)","GPU utilization median (before → after)"),N(e.BeforeUtil)+" → "+N(e.AfterUtil)+" %");
     Row(b,T(ko,"감속 사유 원시 값 (전 → 후)","Raw clock-event reasons (before → after)"),(String.IsNullOrEmpty(e.BeforeReasons)?missing:e.BeforeReasons)+" → "+(String.IsNullOrEmpty(e.AfterReasons)?missing:e.AfterReasons));
    }
   });
  }
  if(frameLimited)b.Append("<p>").Append(Esc(T(ko,"프레임 분석 범위가 제한적입니다. 끊김 후보가 없더라도 정상이라는 의미는 아닙니다.","Frame analysis coverage is limited. No detected candidates does not mean gameplay was normal."))).Append("</p>");
  b.Append("<div class=\"grid\">");
  ReportMetric cpu=data.Get("cpu_total_pct"),core=data.Get("core_max_pct"),gpu=data.Get("gpu_busiest_engine_pct"),ram=data.Get("available_ram_mib"),ct=data.Get("cpu_temp_c"),gt=data.Get("gpu_temp_c"),rd=data.Get("disk_read_max_ms"),wr=data.Get("disk_write_max_ms");
  bool cpuError=s.Failed&&s.Error.StartsWith("CPU:",StringComparison.OrdinalIgnoreCase);
  Card(b,"CPU",cpuError?attention:cpu.Count>0||s.CpuRounds>0?observed:missing,cpuError?"warn-tag":cpu.Count>0||s.CpuRounds>0?"tag":"na",T(ko,"높은 CPU 사용률은 작업 중 나타날 수 있으며, 단독으로 병목이나 CPU 손상을 증명하지 않습니다.","High CPU usage can occur during normal workloads and does not establish a bottleneck or CPU damage."),delegate(){
   Row(b,T(ko,"최고 전체 사용률","Peak total utilization"),Metric(ko,cpu,false,"%"));
   Row(b,T(ko,"최고 논리 코어 사용률","Peak logical CPU utilization"),Metric(ko,core,false,"%"));
   Row(b,T(ko,"완료된 합성 연산 라운드","Completed stress rounds"),s.CpuRounds>0?Count(s.CpuRounds):s.CPU?missing:notRun);
  });
  bool ramError=s.RamErrors>0||(s.Failed&&s.Error.StartsWith("RAM:",StringComparison.OrdinalIgnoreCase));
  Card(b,T(ko,"시스템 메모리 (RAM)","System memory (RAM)"),ramError?attention:ram.Count>0||s.RamPasses>0?observed:missing,ramError?"warn-tag":ram.Count>0||s.RamPasses>0?"tag":"na",T(ko,"합성 메모리 검증은 할당된 일부 영역에 한정되며 전체 RAM의 무결성을 보장하지 않습니다.","The stress check covers only the allocated memory region, not all installed RAM."),delegate(){
   Row(b,T(ko,"최소 사용 가능 메모리","Lowest available memory"),Metric(ko,ram,true,"MiB"));
   Row(b,T(ko,"완료된 검증 횟수","Completed verification passes"),s.RamPasses>0?Count(s.RamPasses):s.RAM?missing:notRun);
   Row(b,T(ko,"데이터 불일치","Data mismatches"),s.RamErrors>0||s.RamPasses>0?Count(s.RamErrors):s.RAM?missing:notRun);
  });
  bool gpuError=s.VramErrors>0||(s.Failed&&s.Error.StartsWith("GPU:",StringComparison.OrdinalIgnoreCase));
  Card(b,"GPU",gpuError?attention:gpu.Count>0||s.GpuFrames>0||s.VramPasses>0?observed:missing,gpuError?"warn-tag":gpu.Count>0||s.GpuFrames>0||s.VramPasses>0?"tag":"na",T(ko,"GPU 엔진 사용률은 그래픽 카드 전체 부하와 다를 수 있으며 VRAM 검증은 일부 영역의 읽기 검사입니다.","Engine utilization is not necessarily total GPU load. VRAM readback checks only a limited region."),delegate(){
   Row(b,T(ko,"최대 GPU 엔진 사용률","Peak busiest-engine utilization"),Metric(ko,gpu,false,"%"));
   Row(b,T(ko,"합성 GPU 제출 횟수","Synthetic GPU submissions"),s.GpuFrames>0?Count(s.GpuFrames):s.GPU?missing:notRun);
   Row(b,T(ko,"완료된 VRAM 검증 횟수","Completed VRAM passes"),s.VramPasses>0?Count(s.VramPasses):s.Vram?missing:notRun);
   Row(b,T(ko,"VRAM 데이터 불일치","VRAM mismatches"),s.VramErrors>0||s.VramPasses>0?Count(s.VramErrors):s.Vram?missing:notRun);
  });
  bool diskError=s.Failed&&s.Error.StartsWith("DISK:",StringComparison.OrdinalIgnoreCase);
  Card(b,T(ko,"저장장치","Storage"),diskError?attention:rd.Count>0||wr.Count>0||s.DiskOps>0?observed:missing,diskError?"warn-tag":rd.Count>0||wr.Count>0||s.DiskOps>0?"tag":"na",T(ko,"응답시간은 측정 표본의 디스크별 평균 중 최대값입니다. 디스크 수명이나 고장 여부를 판단하는 SMART 검사는 아닙니다.","Latency is the maximum observed per-disk sample average. This is not a SMART or drive-health test."),delegate(){
   Row(b,T(ko,"최고 읽기 평균 응답시간","Peak sampled average read latency"),Metric(ko,rd,false,"ms"));
   Row(b,T(ko,"최고 쓰기 평균 응답시간","Peak sampled average write latency"),Metric(ko,wr,false,"ms"));
   Row(b,T(ko,"합성 디스크 작업 횟수","Synthetic disk operations"),s.DiskOps>0?Count(s.DiskOps):s.Disk?missing:notRun);
  });
  Card(b,T(ko,"온도","Temperature"),s.ThermalLimitReached?attention:ct.Count>0||gt.Count>0?observed:missing,s.ThermalLimitReached?"warn-tag":ct.Count>0||gt.Count>0?"tag":"na",T(ko,"설정된 온도 제한은 도구의 안전 기준입니다. 제조사 한계나 스로틀링 판정값은 아닙니다.","Configured temperature limits are tool safety thresholds, not manufacturer limits or throttling determinations."),delegate(){
   Row(b,T(ko,"보호 대상 GPU","Protected GPU target"),s.GpuTarget==null?missing:s.GpuTarget.Description);
   Row(b,T(ko,"센서 모드","Sensor mode"),s.SensorMode?T(ko,"설치형 CPU 센서","Installed CPU sensors"):T(ko,"무설치","Portable"));
   Row(b,T(ko,"최고 CPU 온도","Peak CPU temperature"),Metric(ko,ct,false,"°C"));
   Row(b,T(ko,"최고 GPU 온도","Peak GPU temperature"),Metric(ko,gt,false,"°C"));
   Row(b,T(ko,"설정 제한 도달 기록","Configured limit reached"),s.ThermalLimitReached?T(ko,"발생","Observed"):!s.Guard||ct.Count+gt.Count==0?missing:T(ko,"기록 없음 (측정 범위에 한함)","Not recorded (within measurements)"));
  });
  bool wheaAvailable=s.WheaSessionScans>0&&s.WheaStatus.StartsWith("OK (history + session",StringComparison.Ordinal);
  Card(b,T(ko,"Windows 하드웨어 오류 기록","Windows hardware error records"),s.WheaSessionCount>0?attention:wheaAvailable?observed:missing,s.WheaSessionCount>0?"warn-tag":wheaAvailable?"tag":"na",T(ko,"WHEA는 Windows에 보고된 하드웨어 관련 이벤트입니다. 하나의 부품 고장으로 확정할 수 없습니다.","WHEA contains Windows-reported hardware-related events. These do not identify a failed component by themselves."),delegate(){
   Row(b,T(ko,"기록 중 새로 수집된 이벤트","Events collected during recording"),wheaAvailable||s.WheaSessionCount>0?Count(s.WheaSessionCount):missing);
   Row(b,T(ko,"완료된 세션 질의","Completed session queries"),Count(s.WheaSessionScans));
   Row(b,T(ko,"수집 제한","Collection limit"),T(ko,"질의당 최대 100건","Up to 100 per query"));
  });
  b.Append("</div><section><h2>").Append(Esc(T(ko,"다음 확인 사항","Next checks"))).Append("</h2><ul>");
  if(anomaly||frameLimited)b.Append("<li>").Append(Esc(T(ko,"끊김이 발생한 시점의 전문가용 프레임·CPU·GPU·디스크 로그를 함께 확인하세요.","Review the technical frame, CPU, GPU and storage logs around the reported interruptions."))).Append("</li>");
  if(error)b.Append("<li>").Append(Esc(T(ko,"오류 및 안전 중단 기록을 담당 기술자에게 전달하여 확인하세요. 추가 부하 시험은 원인을 확인한 후 진행하세요.","Share error and safety-stop records with a technician. Investigate before running more stress tests."))).Append("</li>");
  if(!s.Guard||ct.Count==0||gt.Count==0)b.Append("<li>").Append(Esc(T(ko,"온도 자료가 없거나 일부만 있습니다. 필요 시 게임과 분리된 환경에서 센서 확인을 진행하세요.","Temperature coverage is missing or partial. If needed, check sensors separately from gameplay."))).Append("</li>");
  b.Append("<li>").Append(Esc(T(ko,"증상이 지속되면 원본 로그를 기술자에게 전달하세요. 검출된 현상이 없더라도 부품 정상 판정은 아닙니다.","If symptoms persist, share the original logs with a technician. No detected event does not certify hardware health."))).Append("</li></ul></section><footer><p>").Append(Esc(T(ko,"시스템 CSV 측정 표본: ","System CSV measurement rows: ")+Count(data.Rows)+(data.Readable?"":T(ko," (읽기 실패 또는 부분 기록)"," (read failed or partial)")))).Append("</p><p>").Append(Esc(T(ko,"측정 및 진단 기준은 SHUVI LoadKit README와 전문가용 로그를 참조하세요.","See the SHUVI LoadKit README and technical logs for measurement definitions and limits."))).Append("</p></footer></main></body></html>");
  return b.ToString();
 }
 public static void Write(Session s,FrameAnalysis frames,bool completed,double elapsed){
  var data=ReportStats.Read(s.BasePath+".csv");
  string ko=s.BasePath+"-report-ko.html",en=s.BasePath+"-report-en.html";
  File.WriteAllText(ko+".tmp",Render(s,frames,data,true,completed,elapsed),new System.Text.UTF8Encoding(true));
  File.WriteAllText(en+".tmp",Render(s,frames,data,false,completed,elapsed),new System.Text.UTF8Encoding(true));
  File.Move(ko+".tmp",ko);File.Move(en+".tmp",en);
 }
 public static void SelfTest(){
  var s=new Session{BasePath="load-test&'",CPU=true,RAM=true,Guard=false};
  var empty=new ReportStats();
  string ko=Render(s,null,empty,true,false,1),en=Render(s,null,empty,false,false,1);
  if(!ko.Contains("lang=\"ko\"")||!en.Contains("lang=\"en\"")||!ko.Contains("미측정 / 자료 부족")||!en.Contains("Not measured / insufficient data")||Esc("<test>&\"'")!="&lt;test&gt;&amp;&quot;&#39;"||!en.Contains("load-test&amp;&#39;-report-ko.html"))throw new Exception("Bilingual report / HTML escaping regression");
  s.Capture=true;s.Frames=new FrameCapture();s.Frames.Status="Capture complete (30 valid intervals)";s.RamPasses=2;s.RamErrors=1;s.ThermalLimitReached=true;
  var f=new FrameAnalysis{Parsed=true,HasQpc=true,Valid=30,Stutters=2,Drops=1,Evaluated=3,MaxDropSeconds=4};
  empty.Get("cpu_total_pct").Add(42);
  en=Render(s,f,empty,false,true,10);
  if(!en.Contains("Records require review")||!en.Contains("42.0 % (samples: 1)")||!en.Contains("Sustained frame-drop intervals</th><td>1</td>")||!en.Contains("Data mismatches</th><td>1</td>"))throw new Exception("Report evidence regression");
  f.Evaluated=0;f.Drops=0;en=Render(s,f,empty,false,true,10);
  if(!en.Contains("Sustained frame-drop intervals</th><td>Not measured / insufficient data</td>"))throw new Exception("Insufficient frame coverage regression");
  string path=Path.Combine(Path.GetTempPath(),"shuvi-report-test-"+Guid.NewGuid().ToString("N"));
  try{File.WriteAllText(path,"phase,cpu_total_pct,available_ram_mib\r\nPASSIVE,42,1000\r\nPASSIVE,,2000\r\nSTOP,99,1\r\n");var m=ReportStats.Read(path);if(m.Rows!=2||m.Get("cpu_total_pct").Max!=42||m.Get("cpu_total_pct").Count!=1||m.Get("available_ram_mib").Min!=1000)throw new Exception("CSV report statistics regression");}finally{if(File.Exists(path))File.Delete(path);}
  string dir=Path.Combine(Path.GetTempPath(),"shuvi-report-output-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
  try{s.BasePath=Path.Combine(dir,"load-test");Write(s,f,true,10);string k=s.BasePath+"-report-ko.html",e=s.BasePath+"-report-en.html";if(!File.ReadAllText(k).Contains("href=\"load-test-report-en.html\"")||!File.ReadAllText(e).Contains("href=\"load-test-report-ko.html\"")||Directory.GetFiles(dir,"*.tmp").Length!=0)throw new Exception("Bilingual report file output regression");}
  finally{Directory.Delete(dir,true);}
 }
}

internal sealed class CoreSample {public string Name;public CoreMap Map;public double Usage,Frequency,Performance,Dpc,Interrupt;}
internal sealed class GpuSample {public string Name,Engine;public int Pid;public double Usage;}
internal sealed class PerfSample {
 public long Stamp;public DateTime Time;public string CpuStatus="",GpuStatus="";
 public List<CoreSample> Cores=new List<CoreSample>();public List<GpuSample> Gpus=new List<GpuSample>();
 public double GpuBusy=Double.NaN,GameGpuBusy=Double.NaN,HighCpu=Double.NaN,FastCpu=Double.NaN,SlowCpu=Double.NaN;
 public double FastFreqMin=Double.NaN,FastFreqMax=Double.NaN,SlowFreqMin=Double.NaN,SlowFreqMax=Double.NaN,FastPerfMin=Double.NaN,FastPerfMax=Double.NaN,SlowPerfMin=Double.NaN,SlowPerfMax=Double.NaN,DpcMax=Double.NaN,InterruptMax=Double.NaN;
 public double FastActiveFreqMin=Double.NaN,FastActiveFreqMax=Double.NaN,SlowActiveFreqMin=Double.NaN,SlowActiveFreqMax=Double.NaN,FastActivePerfMin=Double.NaN,FastActivePerfMax=Double.NaN,SlowActivePerfMin=Double.NaN,SlowActivePerfMax=Double.NaN;
 public int FastActiveCount,SlowActiveCount;public bool HasClasses;
 public static PerfSample Read(Dictionary<string,CoreMap> map,int pid){
  var sample=new PerfSample();sample.Stamp=Stopwatch.GetTimestamp();sample.Time=DateTime.Now;
  try{using(var q=LogText.Query("SELECT * FROM Win32_PerfFormattedData_Counters_ProcessorInformation"))using(var rows=q.Get()){
   foreach(System.Management.ManagementObject o in rows)using(o){
    string n=LogText.Str(o,"Name");if(n.IndexOf("_Total",StringComparison.OrdinalIgnoreCase)>=0)continue;
    CoreMap c;map.TryGetValue(n,out c);var s=new CoreSample{Name=n,Map=c,Usage=LogText.Number(o,"PercentProcessorTime"),Frequency=LogText.Number(o,"ProcessorFrequency"),Performance=LogText.Number(o,"PercentProcessorPerformance"),Dpc=LogText.Number(o,"PercentDPCTime"),Interrupt=LogText.Number(o,"PercentInterruptTime")};sample.Cores.Add(s);
   }}
   sample.Aggregate(map);
   sample.CpuStatus=sample.Cores.Count>0?"OK":"NO CPU COUNTERS";
  }catch(Exception e){sample.CpuStatus="CPU: "+e.Message;}
  try{
   var engines=new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);var gameEngines=new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);
   using(var q=LogText.Query("SELECT Name,UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine"))using(var rows=q.Get()){
    foreach(System.Management.ManagementObject o in rows)using(o){
     string n=LogText.Str(o,"Name");double usage=LogText.Number(o,"UtilizationPercentage");int process=-1;string engine=n;
     if(n.StartsWith("pid_",StringComparison.OrdinalIgnoreCase)){int end=n.IndexOf('_',4);int parsed;if(end>4&&Int32.TryParse(n.Substring(4,end-4),out parsed)){process=parsed;engine=n.Substring(end+1);}}
     if(Double.IsNaN(usage)||Double.IsInfinity(usage)||usage<0)continue;
     sample.Gpus.Add(new GpuSample{Name=n,Engine=engine,Pid=process,Usage=usage});
     double old;engines.TryGetValue(engine,out old);engines[engine]=old+usage;
     if(pid>0&&process==pid){gameEngines.TryGetValue(engine,out old);gameEngines[engine]=old+usage;}
    }}
   foreach(double x in engines.Values)sample.GpuBusy=Max(sample.GpuBusy,Math.Min(100,x));
   foreach(double x in gameEngines.Values)sample.GameGpuBusy=Max(sample.GameGpuBusy,Math.Min(100,x));
   sample.GpuStatus=sample.Gpus.Count>0?"OK":"NO GPU COUNTERS";
  }catch(Exception e){sample.GpuStatus="GPU: "+e.Message;}
  return sample;
 }
 public void Aggregate(Dictionary<string,CoreMap> map){
   int min=256,max=-1;foreach(var c in map.Values){min=Math.Min(min,c.Efficiency);max=Math.Max(max,c.Efficiency);}
   HasClasses=max>min;
   foreach(var c in Cores){
    HighCpu=Max(HighCpu,c.Usage);
    DpcMax=Max(DpcMax,c.Dpc);InterruptMax=Max(InterruptMax,c.Interrupt);
    if(c.Map!=null&&max>min){
     if(c.Map.Efficiency==max){FastCpu=Max(FastCpu,c.Usage);FastFreqMin=Min(FastFreqMin,c.Frequency);FastFreqMax=Max(FastFreqMax,c.Frequency);FastPerfMin=Min(FastPerfMin,c.Performance);FastPerfMax=Max(FastPerfMax,c.Performance);if(c.Usage>=50&&c.Usage<=100){FastActiveCount++;FastActiveFreqMin=Min(FastActiveFreqMin,c.Frequency);FastActiveFreqMax=Max(FastActiveFreqMax,c.Frequency);FastActivePerfMin=Min(FastActivePerfMin,c.Performance);FastActivePerfMax=Max(FastActivePerfMax,c.Performance);}}
     if(c.Map.Efficiency==min){SlowCpu=Max(SlowCpu,c.Usage);SlowFreqMin=Min(SlowFreqMin,c.Frequency);SlowFreqMax=Max(SlowFreqMax,c.Frequency);SlowPerfMin=Min(SlowPerfMin,c.Performance);SlowPerfMax=Max(SlowPerfMax,c.Performance);if(c.Usage>=50&&c.Usage<=100){SlowActiveCount++;SlowActiveFreqMin=Min(SlowActiveFreqMin,c.Frequency);SlowActiveFreqMax=Max(SlowActiveFreqMax,c.Frequency);SlowActivePerfMin=Min(SlowActivePerfMin,c.Performance);SlowActivePerfMax=Max(SlowActivePerfMax,c.Performance);}}
    }
   }
 }
 public static void SelfTest(){
  var map=new Dictionary<string,CoreMap>();var fast=new CoreMap{Efficiency=1};var slow=new CoreMap{Efficiency=0};map["a"]=fast;map["b"]=slow;
  var p=new PerfSample();
  p.Cores.Add(new CoreSample{Map=fast,Usage=10,Frequency=800,Performance=20});
  p.Cores.Add(new CoreSample{Map=fast,Usage=50,Frequency=5000,Performance=120});
  p.Cores.Add(new CoreSample{Map=fast,Usage=80,Frequency=4800,Performance=115});
  p.Cores.Add(new CoreSample{Map=slow,Usage=49,Frequency=800,Performance=30});
  p.Cores.Add(new CoreSample{Map=slow,Usage=Double.NaN,Frequency=900,Performance=40});
  p.Aggregate(map);
  if(p.FastFreqMin!=800||p.FastActiveFreqMin!=4800||p.FastActiveFreqMax!=5000||p.FastActivePerfMin!=115||p.FastActiveCount!=2||p.SlowActiveCount!=0||!Double.IsNaN(p.SlowActiveFreqMin))throw new Exception("Active logical CPU aggregation regression");
 }
 static double Max(double a,double b){if(Double.IsNaN(b)||Double.IsInfinity(b))return a;return Double.IsNaN(a)?b:Math.Max(a,b);}
 static double Min(double a,double b){if(Double.IsNaN(b)||Double.IsInfinity(b))return a;return Double.IsNaN(a)?b:Math.Min(a,b);}
}
internal static class HardwareDiagnostics {
 public static void Run(Session s){
  try{
   Dictionary<string,CoreMap> map;
   try{map=CoreMap.Read();}catch{map=new Dictionary<string,CoreMap>();}
   using(var cp=new StreamWriter(s.BasePath+"-cores.csv",false,new System.Text.UTF8Encoding(true)))
   using(var gp=new StreamWriter(s.BasePath+"-gpu-engines.csv",false,new System.Text.UTF8Encoding(true)))
   using(var events=new StreamWriter(s.BasePath+"-counter-events.csv",false,new System.Text.UTF8Encoding(true))){
    cp.WriteLine("timestamp,qpc_ticks,instance,group,logical_cpu,physical_core,efficiency_class,processor_time_pct,reported_frequency_mhz,processor_performance_pct,dpc_time_pct,interrupt_time_pct");
    gp.WriteLine("timestamp,qpc_ticks,instance,pid,engine,utilization_pct");events.WriteLine("timestamp,qpc_ticks,status");events.Flush();var retry=new BoundedQuery();bool recovering=false;
    while(s.Live){
     PerfSample value;int pid=s.Capture&&s.Frames!=null?s.Frames.Pid:0;string status;
     if(!retry.Try(s,delegate(){return PerfSample.Read(map,pid);},6000,out value,out status)){
      s.Performance=null;s.DiagnosticStatus=status;recovering=true;BoundedQuery.Event(events,status);BoundedQuery.Pause(s,1000);continue;
     }
     if(recovering){BoundedQuery.Event(events,"Recovered after skipped sample");recovering=false;}
     s.Performance=value;s.DiagnosticStatus=value.CpuStatus+" / "+value.GpuStatus;
     string stamp=value.Time.ToString("o")+","+value.Stamp.ToString(CultureInfo.InvariantCulture)+",";
     foreach(var c in value.Cores){CoreMap m=c.Map;cp.WriteLine(stamp+LogText.Q(c.Name)+","+(m==null?"":m.Group.ToString())+","+(m==null?"":m.Logical.ToString())+","+(m==null?"":m.Core.ToString())+","+(m==null?"":m.Efficiency.ToString())+","+LogText.N(c.Usage)+","+LogText.N(c.Frequency)+","+LogText.N(c.Performance)+","+LogText.N(c.Dpc)+","+LogText.N(c.Interrupt));}
     foreach(var g in value.Gpus)gp.WriteLine(stamp+LogText.Q(g.Name)+","+(g.Pid<0?"":g.Pid.ToString())+","+LogText.Q(g.Engine)+","+LogText.N(g.Usage));
     cp.Flush();gp.Flush();if(value.CpuStatus!="OK"||value.GpuStatus!="OK")BoundedQuery.Event(events,s.DiagnosticStatus);BoundedQuery.Pause(s,1000);
    }
   }
  }catch(Exception e){s.Performance=null;s.DiagnosticStatus="Counter logging unavailable: "+e.Message;}
 }
 public static void Machine(Session s){
  try{using(var w=new StreamWriter(s.BasePath+"-system-info.txt",false,new System.Text.UTF8Encoding(true))){
   w.WriteLine("SHUVI system metadata | "+DateTime.Now.ToString("o"));
   w.Flush();
   try{
    using(var key=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0")){
     if(key!=null){w.WriteLine("ProcessorNameString: "+key.GetValue("ProcessorNameString"));object rev=key.GetValue("Update Revision");byte[] b=rev as byte[];
      w.WriteLine("Microcode Update Revision raw: "+(b!=null?BitConverter.ToString(b):(rev==null?"N/A":rev.ToString())));
      if(b!=null&&b.Length==8&&BitConverter.ToUInt32(b,0)==0)w.WriteLine("Microcode candidate (high DWORD; verify in BIOS/HWiNFO): 0x"+BitConverter.ToUInt32(b,4).ToString("X"));
     }
    }
   }catch(Exception e){w.WriteLine("Registry: "+e.Message);}
   string[] tables={"Win32_BaseBoard","Win32_BIOS","Win32_Processor","Win32_PhysicalMemory"};string[][] keys={new[]{"Manufacturer","Product","Version"},new[]{"Manufacturer","SMBIOSBIOSVersion","ReleaseDate"},new[]{"Name","NumberOfCores","NumberOfLogicalProcessors","MaxClockSpeed"},new[]{"DeviceLocator","Manufacturer","PartNumber","Capacity","Speed","ConfiguredClockSpeed","ConfiguredVoltage","SMBIOSMemoryType"}};
   for(int i=0;i<tables.Length;i++)try{using(var q=LogText.Query("SELECT * FROM "+tables[i]))using(var rows=q.Get()){foreach(System.Management.ManagementObject o in rows)using(o){w.WriteLine("["+tables[i]+"]");foreach(string k in keys[i])w.WriteLine(k+": "+LogText.Str(o,k));}}w.Flush();}catch(Exception e){w.WriteLine(tables[i]+": "+e.Message);s.MetadataStatus="Partial: "+tables[i];}
  }}catch(Exception e){s.MetadataStatus=e.Message;}
 }
 public static void Events(Session s){
  try{
   using(var w=new StreamWriter(s.BasePath+"-whea.csv",false,new System.Text.UTF8Encoding(true))){
    w.WriteLine("phase,event_time,record_id,event_id,level,event_xml");w.Flush();
    var seen=new HashSet<long>();DateTime start=s.StartTime;
    s.WheaHistoryCount=ReadEvents(w,seen,start,"history");s.WheaStatus="OK (history cap 100)";while(s.Live){for(int i=0;i<50&&s.Live;i++)Thread.Sleep(100);s.WheaSessionCount+=ReadEvents(w,seen,start,"session");s.WheaSessionScans++;}
    s.WheaStatus="OK (history + session, per-query cap 100)";
   }
  }catch(Exception e){s.WheaStatus="WHEA unavailable: "+e.Message;}
 }
 static int ReadEvents(StreamWriter w,HashSet<long> seen,DateTime start,string phase){
  int added=0;
  string filter="*[System[Provider[@Name='Microsoft-Windows-WHEA-Logger'] and TimeCreated[timediff(@SystemTime) <= 604800000]]]";
  var query=new System.Diagnostics.Eventing.Reader.EventLogQuery("System",System.Diagnostics.Eventing.Reader.PathType.LogName,filter);query.ReverseDirection=true;
  using(var reader=new System.Diagnostics.Eventing.Reader.EventLogReader(query)){
   for(int i=0;i<100;i++){
    using(var rec=reader.ReadEvent(TimeSpan.FromMilliseconds(250))){
     if(rec==null)break;if(phase=="session"&&rec.TimeCreated.HasValue&&rec.TimeCreated.Value<start)break;if(phase=="history"&&rec.TimeCreated.HasValue&&rec.TimeCreated.Value>=start)continue;
     long id=rec.RecordId.HasValue?rec.RecordId.Value:-1;if(id>=0&&!seen.Add(id))continue;
     w.WriteLine(phase+","+LogText.Q(rec.TimeCreated.HasValue?rec.TimeCreated.Value.ToString("o"):"")+","+id+","+rec.Id+","+rec.Level+","+LogText.Q(rec.ToXml()));added++;
    }
   }
  }w.Flush();return added;
 }
}
internal sealed class SensorDatum {public string Id,Name,Type;public double Value;}

internal static class ExistingNvidia {
 public static string Find(){
  string exe=Path.Combine(Environment.SystemDirectory,"nvidia-smi.exe");
  if(File.Exists(exe))return exe;
  exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"NVIDIA Corporation","NVSMI","nvidia-smi.exe");
  return File.Exists(exe)?exe:null;
 }
 public static string Query(string fields){
  string exe=Find();if(exe==null)throw new Exception("Existing NVIDIA driver telemetry not available");
  string result="",error="";
  using(var p=new Process()){
   p.StartInfo=new ProcessStartInfo(exe,"--query-gpu="+fields+" --format=csv,noheader,nounits"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
   p.OutputDataReceived+=delegate(object sender,DataReceivedEventArgs e){if(e.Data!=null)result+=e.Data+"\n";};
   p.ErrorDataReceived+=delegate(object sender,DataReceivedEventArgs e){if(e.Data!=null)error+=e.Data+"\n";};
   p.Start();p.BeginOutputReadLine();p.BeginErrorReadLine();
   if(!p.WaitForExit(2500)){p.Kill();p.WaitForExit(1000);throw new Exception("NVIDIA temperature query timeout");}
   p.WaitForExit();if(p.ExitCode!=0)throw new Exception("NVIDIA temperature query failed: "+error.Trim());
  }return result;
 }
}
// NVIDIA PCI IDs use (device << 16) | vendor. UUID pins subsequent temperature samples.
internal sealed class NvidiaTarget {
 public string Uuid,Description;public uint Pci,Subsystem;public double Temperature;
 public const string Fields="uuid,pci.device_id,pci.sub_device_id,temperature.gpu";
 static bool Hex(string value,out uint number){
  value=value.Trim();if(value.StartsWith("0x",StringComparison.OrdinalIgnoreCase))value=value.Substring(2);
  return UInt32.TryParse(value,NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out number);
 }
 public static List<NvidiaTarget> Parse(string text){
  var rows=new List<NvidiaTarget>();var ids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(string line in text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
   var c=FrameCapture.CSV(line);Guid guid;uint pci,sub;double temp;
   if(c.Length!=4)throw new Exception("Invalid NVIDIA identity row: expected 4 columns");
   string uuid=c[0].Trim();
   if(!uuid.StartsWith("GPU-",StringComparison.OrdinalIgnoreCase)||!Guid.TryParse(uuid.Substring(4),out guid)||!ids.Add(uuid)||!Hex(c[1],out pci)||!Hex(c[2],out sub)||(pci&0xffff)!=0x10de||pci>>16==0)throw new Exception("Invalid/duplicate NVIDIA PCI identity");
   if(!Double.TryParse(c[3].Trim(),NumberStyles.Float,CultureInfo.InvariantCulture,out temp)||!ThermalReading.Valid(temp))temp=Double.NaN;
   rows.Add(new NvidiaTarget{Uuid=uuid,Pci=pci,Subsystem=sub,Temperature=temp});
  }
  if(rows.Count==0)throw new Exception("No NVIDIA identity rows");
  return rows;
 }
 // Model and subsystem must match exactly and must identify only one physical NVIDIA GPU.
 public static NvidiaTarget Match(List<NvidiaTarget> rows,uint vendor,uint device,uint subsystem){
  if(vendor!=0x10de||device==0||device>0xffff||subsystem==0)return null;
  uint wanted=(device<<16)|vendor;
  NvidiaTarget found=null;
  foreach(var row in rows)if(row.Pci==wanted&&row.Subsystem==subsystem){if(found!=null)return null;found=row;}
  return found;
 }
 public static NvidiaTarget Refresh(List<NvidiaTarget> rows,NvidiaTarget target){
  if(target==null)return null;
  var found=Match(rows,target.Pci&0xffff,target.Pci>>16,target.Subsystem);
  return found!=null&&String.Equals(found.Uuid,target.Uuid,StringComparison.OrdinalIgnoreCase)?found:null;
 }
 public string Label{get{return (String.IsNullOrEmpty(Description)?"NVIDIA GPU":Description)+" | "+Uuid+" | PCI "+Pci.ToString("X8")+" / "+Subsystem.ToString("X8");}}
 public static void SelfTest(){
  const string a="GPU-00000000-0000-0000-0000-000000000001",b="GPU-00000000-0000-0000-0000-000000000002";
  string row=a+", 0x248410DE, 0x123410DE, 60";
  var one=Parse(row);var target=Match(one,0x10de,0x2484,0x123410de);
  if(target==null||target.Uuid!=a||Match(one,0x8086,0x2484,0x123410de)!=null||Match(one,0x10de,0x2485,0x123410de)!=null)throw new Exception("GPU PCI identity matching");
  var other=Parse(row+"\n"+b+", 0x278610DE, 0x123410DE, 70");
  if(Refresh(other,target)==null||Match(other,0x10de,0x2786,0x123410de)==null)throw new Exception("Distinct GPUs should match uniquely");
  if(Refresh(Parse(row+"\n"+b+", 0x248410DE, 0x123410DE, 60"),target)!=null)throw new Exception("Identical physical GPU identity must be rejected");
  if(Refresh(Parse(b+", 0x248410DE, 0x123410DE, 60"),target)!=null)throw new Exception("Replacement GPU UUID mismatch");
  if(!Double.IsNaN(Refresh(Parse(a+", 0x248410DE, 0x123410DE, N/A"),target).Temperature))throw new Exception("Invalid target sensor accepted");
 }
}
internal sealed class ThermalReading {
 public double CPU=Double.NaN,GPU=Double.NaN;public long Stamp;public DateTime Time;public string Info="";public List<SensorDatum> Sensors=new List<SensorDatum>();public int GpuCount;public string GpuUuid;
 public static bool Valid(double v){return !Double.IsNaN(v)&&!Double.IsInfinity(v)&&v>0&&v<150;}
 public static double Max(double a,double b){return Valid(a)?Math.Max(a,b):b;}
 public static ThermalReading ParseNvidia(string text){
  var r=new ThermalReading();
  foreach(string line in text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
   r.GpuCount++;var c=FrameCapture.CSV(line);double v;
   if(c.Length!=2||!Double.TryParse(c[1].Trim(),NumberStyles.Float,CultureInfo.InvariantCulture,out v)||!Valid(v))continue;
   r.GPU=Max(r.GPU,v);r.Sensors.Add(new SensorDatum{Id="nvidia/"+c[0].Trim(),Name="GPU temperature",Type="Temperature",Value=v});
  }
  r.Stamp=Stopwatch.GetTimestamp();r.Time=DateTime.Now;r.Info="Existing NVIDIA driver";return r;
 }
 public static ThermalReading Read(Session s){
  if(s.GPU||s.Vram){
   long stamp=Stopwatch.GetTimestamp();
   var target=NvidiaTarget.Refresh(NvidiaTarget.Parse(ExistingNvidia.Query(NvidiaTarget.Fields)),s.GpuTarget);
   var r=new ThermalReading{Stamp=stamp,Time=DateTime.Now,Info="NVIDIA matched PCI/UUID"};
   if(target!=null){r.GpuCount=1;r.GpuUuid=target.Uuid;r.GPU=target.Temperature;if(Valid(r.GPU))r.Sensors.Add(new SensorDatum{Id="nvidia/"+target.Uuid,Name="Matched GPU temperature",Type="Temperature",Value=r.GPU});}
   return r;
  }
  return ParseNvidia(ExistingNvidia.Query("index,temperature.gpu"));
 }
 public bool CpuPackagesValid;
 public static ThermalReading ParseHost(string line,long seq,long stamp){
  if(String.IsNullOrEmpty(line)||line.Length>1048576)throw new Exception("Sensor host closed or invalid response");
  string[] a=line.Split('\t');if(a.Length<2||a[0]!="SHUVI1"||a[1]!=seq.ToString(CultureInfo.InvariantCulture)||(a.Length-2)%4!=0)throw new Exception("Sensor host protocol failure");
  var r=new ThermalReading();var cpus=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var packages=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  for(int i=2;i<a.Length;i+=4){
   string id=System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(a[i])),name=System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(a[i+1])),type=a[i+2];double v;
   if(!Double.TryParse(a[i+3],NumberStyles.Float,CultureInfo.InvariantCulture,out v)||Double.IsNaN(v)||Double.IsInfinity(v))continue;
   if(type=="CpuHardware"){cpus.Add(id);continue;}
   r.Sensors.Add(new SensorDatum{Id=id,Name=name,Type=type,Value=v});
  }
  foreach(var sensor in r.Sensors){
   if(sensor.Type!="Temperature"||!Valid(sensor.Value)||sensor.Name.IndexOf("Distance to Tj",StringComparison.OrdinalIgnoreCase)>=0)continue;
   string name=sensor.Name.ToLowerInvariant();
   foreach(string cpu in cpus)if(sensor.Id.StartsWith(cpu+"/",StringComparison.OrdinalIgnoreCase)){
    bool package=name=="cpu package"||name=="core (tctl/tdie)"||name=="core (tctl)"||name=="core (tdie)"||name=="cpu (tctl/tdie)";
    if(package)packages.Add(cpu);
    if(package||name.StartsWith("cpu core")||name=="core max"||name.StartsWith("core #")||name.StartsWith("ccd"))r.CPU=Max(r.CPU,sensor.Value);
   }
  }
  r.CpuPackagesValid=cpus.Count>0&&packages.SetEquals(cpus);
  r.Stamp=stamp;r.Time=DateTime.Now;r.Info="LibreHardwareMonitor SensorHost";return r;
 }
 public void MergeGpu(ThermalReading g){GPU=g.GPU;GpuCount=g.GpuCount;GpuUuid=g.GpuUuid;Sensors.AddRange(g.Sensors);Stamp=Math.Min(Stamp,g.Stamp);}
 public static string HostFixture(string id,string name,string type,double value){
  return "\t"+Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(id))+"\t"+Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(name))+"\t"+type+"\t"+value.ToString(CultureInfo.InvariantCulture);
 }
}
internal sealed class SensorHost:IDisposable{
 Process p;long sequence;
 public static string Exe(string root){return Path.Combine(root,"sensors","SHUVI_SensorHost.exe");}
 public static bool VerifyHash(string file,string expected){
  if(expected==null||expected.Length!=64||!File.Exists(file))return false;
  using(var sha=System.Security.Cryptography.SHA256.Create())using(var f=File.OpenRead(file))return BitConverter.ToString(sha.ComputeHash(f)).Replace("-","").Equals(expected,StringComparison.OrdinalIgnoreCase);
 }
 public static bool VerifyFiles(string root){
  try{
   string dir=Path.Combine(root,"sensors"),manifest=Path.Combine(dir,"SensorHost.sha256");
   var expected=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(string row in File.ReadAllLines(manifest)){
    int split=row.IndexOf("  ",StringComparison.Ordinal);if(split!=64)return false;
    string name=row.Substring(split+2);
    if(String.IsNullOrEmpty(name)||Path.IsPathRooted(name))return false;
    string full=Path.GetFullPath(Path.Combine(dir,name));
    if(!full.StartsWith(Path.GetFullPath(dir)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||!expected.Add(full)||!VerifyHash(full,row.Substring(0,64)))return false;
   }
   if(!expected.Contains(Exe(root)))return false;
   foreach(string actual in Directory.GetFiles(dir,"*",SearchOption.AllDirectories))if(!String.Equals(actual,manifest,StringComparison.OrdinalIgnoreCase)&&!expected.Contains(actual))return false;
   return true;
  }catch{return false;}
 }
 public SensorHost(string root){
  p=new Process();p.StartInfo=new ProcessStartInfo(Exe(root),"--pipe"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,WorkingDirectory=Path.Combine(root,"sensors")};
  try{p.Start();}catch{p.Dispose();p=null;throw;}
 }
 public ThermalReading Read(Session s){
  long seq=++sequence,stamp=Stopwatch.GetTimestamp();p.StandardInput.WriteLine(seq.ToString(CultureInfo.InvariantCulture));p.StandardInput.Flush();
  var read=p.StandardOutput.ReadLineAsync();var clock=Stopwatch.StartNew();
  int timeout=seq==1?8000:3000;
  while(s.Live&&clock.ElapsedMilliseconds<timeout){if(read.Wait(100))return ThermalReading.ParseHost(read.Result,seq,stamp);}
  throw new Exception("CPU sensor host timeout or stopped");
 }
 public void Dispose(){
  if(p==null)return;
  try{p.StandardInput.Close();if(!p.WaitForExit(1200)){p.Kill();p.WaitForExit(1000);}}catch{}finally{p.Dispose();p=null;}
 }

}
internal static class ThermalGuard {
 public static void Issue(Session s,string reason){
  s.ThermalStatus=reason;if(reason.StartsWith("Temperature limit reached",StringComparison.Ordinal))s.ThermalLimitReached=true;
  if(s.HasLoad||(s.SensorMode&&!s.Capture&&!reason.StartsWith("Temperature limit reached",StringComparison.Ordinal)))s.Fail("Thermal safety",new Exception(reason));
 }
 public static string Check(Session s,ThermalReading reading){
  if(reading==null)return "Sensor unavailable";
  if((s.SensorMode||s.CPU||s.RAM||s.Disk)&&(!s.SensorMode||!reading.CpuPackagesValid||!ThermalReading.Valid(reading.CPU)))return "Required CPU package temperature unavailable (check official PawnIO installation, permissions and CPU support)";
  if((s.GPU||s.Vram)&&(s.GpuTarget==null||reading.GpuCount!=1||!String.Equals(s.GpuTarget.Uuid,reading.GpuUuid,StringComparison.OrdinalIgnoreCase)||!ThermalReading.Valid(reading.GPU)))return "Matched NVIDIA GPU temperature unavailable or identity changed";
  if(!ThermalReading.Valid(reading.CPU)&&!ThermalReading.Valid(reading.GPU))return "Temperature unavailable";
  if(ThermalReading.Valid(reading.CPU)&&reading.CPU>=s.CpuLimit)return "Temperature limit reached. CPU "+LogText.N(reading.CPU)+" C";
  if(ThermalReading.Valid(reading.GPU)&&reading.GPU>=s.GpuLimit)return "Temperature limit reached. GPU "+LogText.N(reading.GPU)+" C";
  return null;
 }
 public static void SelfTest(){
  NvidiaTarget.SelfTest();var target=new NvidiaTarget{Uuid="GPU-00000000-0000-0000-0000-000000000001"};
  var passive=new Session{GpuLimit=85};var hot=ThermalReading.ParseNvidia("0, 90");hot.GpuUuid=target.Uuid;Issue(passive,Check(passive,hot));
  if(passive.Stop||passive.Failed||!passive.ThermalLimitReached)throw new Exception("Passive thermal warning must not stop capture");
  var active=new Session{GPU=true,GpuLimit=85,GpuTarget=target};Issue(active,Check(active,hot));if(!active.Stop||!active.Failed)throw new Exception("Active thermal guard must stop");
  string fixture="SHUVI1\t1"+ThermalReading.HostFixture("/intelcpu/0","CPU","CpuHardware",0)+ThermalReading.HostFixture("/intelcpu/0/temperature/0","CPU Package","Temperature",55)+ThermalReading.HostFixture("/intelcpu/0/temperature/1","CPU Core #1 Distance to TjMax","Temperature",95)+ThermalReading.HostFixture("/intelcpu/0/temperature/2","CPU Core #1","Temperature",61);
  var cpu=ThermalReading.ParseHost(fixture,1,Stopwatch.GetTimestamp());var cs=new Session{SensorMode=true,CPU=true,CpuLimit=90,GpuLimit=85};
  if(!cpu.CpuPackagesValid||cpu.CPU!=61||Check(cs,cpu)!=null)throw new Exception("CPU sensor classification");
  var missing=ThermalReading.ParseHost(fixture+ThermalReading.HostFixture("/intelcpu/1","CPU2","CpuHardware",0),1,Stopwatch.GetTimestamp());
  if(Check(cs,missing)==null)throw new Exception("Missing CPU package accepted");
  var sensorOnly=new Session{SensorMode=true,CpuLimit=90,GpuLimit=85};Issue(sensorOnly,Check(sensorOnly,missing));if(!sensorOnly.Failed)throw new Exception("Sensor probe failure must be explicit");
  var combined=new Session{SensorMode=true,CPU=true,GPU=true,CpuLimit=90,GpuLimit=85,GpuTarget=target};
  if(Check(combined,cpu)==null)throw new Exception("Combined load missing GPU accepted");
  var matched=ThermalReading.ParseNvidia("0, 60");matched.GpuUuid=target.Uuid;cpu.MergeGpu(matched);if(Check(combined,cpu)!=null)throw new Exception("Combined load sensor readiness");

  cpu.CPU=95;Issue(cs,Check(cs,cpu));if(!cs.Stop||!cs.ThermalLimitReached)throw new Exception("CPU overheat protection");
  bool rejected=false;try{ThermalReading.ParseHost(fixture,2,0);}catch{rejected=true;}if(!rejected)throw new Exception("Sensor sequence replay accepted");
  var good=ThermalReading.ParseNvidia("0, 60");good.GpuUuid=target.Uuid;if(Check(new Session{GPU=true,GpuLimit=85,GpuTarget=target},good)!=null||!Double.IsNaN(good.CPU)||good.GpuCount!=1)throw new Exception("NVIDIA temperature parsing regression");
  var bad=ThermalReading.ParseNvidia("0, N/A");bad.GpuUuid=target.Uuid;
  var wrong=ThermalReading.ParseNvidia("0, 60");wrong.GpuUuid="GPU-00000000-0000-0000-0000-000000000002";if(Check(new Session{GPU=true,GpuLimit=85,GpuTarget=target},wrong)==null)throw new Exception("Wrong GPU temperature must block");
  if(Check(new Session{CPU=true,GpuLimit=85},good)==null||Check(new Session{GPU=true,GpuLimit=85,GpuTarget=target},ThermalReading.ParseNvidia("0, 60"))==null||Check(new Session{GPU=true,GpuLimit=85,GpuTarget=target},bad)==null)throw new Exception("Missing/ambiguous sensor must block guarded workloads");
 }
 public static void Run(Session s){
  SensorHost host=null;
  try{
   if(s.SensorMode)host=new SensorHost(s.Root);
   while(s.Live){
    ThermalReading reading=null;Exception problem=null;
    try{
     if(host==null)reading=ThermalReading.Read(s);
     else{reading=host.Read(s);if(s.GPU||s.Vram)reading.MergeGpu(ThermalReading.Read(s));}
    }catch(Exception e){problem=e;}
    if(!s.Live)return;
    if(problem!=null||reading==null){Issue(s,"Temperature source unavailable: "+(problem==null?"":problem.Message));if(s.HasLoad||host!=null)return;BoundedQuery.Pause(s,5000);continue;}
    // A slow initial host response cannot arm a workload with stale temperatures.
    if((Stopwatch.GetTimestamp()-reading.Stamp)/(double)Stopwatch.Frequency>5){
     if(s.ThermalReady){Issue(s,"Temperature samples stale for >5 seconds");return;}
     BoundedQuery.Pause(s,100);continue;
    }
    s.Temperature=reading;string issue=Check(s,reading);
    if(issue!=null){Issue(s,issue);if(s.HasLoad||s.Stop)return;}else{s.ThermalStatus=s.HasLoad?"ARMED":"MONITORING";s.ThermalReady=true;}
    BoundedQuery.Pause(s,1000);
   }
  }catch(Exception e){if(s.Live)Issue(s,"Temperature source unavailable: "+e.Message);}
  finally{if(host!=null)host.Dispose();}
 }
 public static void Watch(Session s){
  while(s.Live){ThermalReading r=s.Temperature;double age=r==null?s.Clock.Elapsed.TotalSeconds:(Stopwatch.GetTimestamp()-r.Stamp)/(double)Stopwatch.Frequency;
   if(age>(s.SensorMode&&!s.ThermalReady?12:5)){Issue(s,"Temperature samples stale for >5 seconds (initial sensor startup allowed 12 seconds)");return;}Thread.Sleep(200);}
 }
}
internal sealed class FrameWindow {
 public string Chain="";public int Count,Slow33,Slow50;public double Fps=Double.NaN,P95=Double.NaN,P99=Double.NaN,Max=Double.NaN;
}
internal sealed class FrameCapture {
 readonly object gate=new object();
 readonly Dictionary<string,List<double>> intervals=new Dictionary<string,List<double>>();
 readonly Dictionary<string,long> totals=new Dictionary<string,long>();
 public volatile string Status="Waiting for PresentMon";
 public long Frames;public int Pid;public string Exe,BasePath;
 public static string[] CSV(string line){
  List<string> a=new List<string>();var b=new System.Text.StringBuilder();bool quote=false;
  for(int i=0;i<line.Length;i++){char c=line[i];if(c=='"'){if(quote&&i+1<line.Length&&line[i+1]=='"'){b.Append('"');i++;}else quote=!quote;}else if(c==','&&!quote){a.Add(b.ToString());b.Length=0;}else b.Append(c);}
  a.Add(b.ToString());return a.ToArray();
 }
 public static int Column(string[] cols,string name){return Array.FindIndex(cols,delegate(string x){return x.Trim().TrimStart('\uFEFF').Equals(name,StringComparison.OrdinalIgnoreCase);});}
 public static bool TryFrame(string[] cols,int mi,int ci,int pi,int target,out string chain,out double ms){
  chain="";ms=0;if(mi<0||ci<0||pi<0||cols.Length<=Math.Max(mi,Math.Max(ci,pi)))return false;
  int pid;if(!Int32.TryParse(cols[pi],out pid)||pid!=target)return false;
  chain=cols[ci];return Double.TryParse(cols[mi],NumberStyles.Float,CultureInfo.InvariantCulture,out ms)&&ms>0&&!Double.IsNaN(ms)&&!Double.IsInfinity(ms);
 }
 public static double Percentile(List<double> sorted,double q){return sorted.Count==0?Double.NaN:sorted[Math.Max(0,(int)Math.Ceiling(q*sorted.Count)-1)];}
 public static void SelfTest(){
  string[] a=CSV("abc,42,\"a,b\",16.7");if(a.Length!=4||a[2]!="a,b")throw new Exception("CSV parser");
  // Actual legacy column spelling from PresentMon v1 metrics and uppercase variant.
  foreach(string spelling in new[]{"msBetweenPresents","MsBetweenPresents"}){
   var h=CSV("Application,ProcessID,SwapChainAddress,Runtime,SyncInterval,PresentFlags,Dropped,QPCTime,msInPresentAPI,"+spelling);
   int mi=Column(h,"MsBetweenPresents"),ci=Column(h,"SwapChainAddress"),pi=Column(h,"ProcessID");
   FrameCapture test=new FrameCapture();for(int i=0;i<25;i++){string chain;double ms;if(!TryFrame(CSV("game.exe,42,0x123,DXGI,1,0,0,123456,0.1,16.7"),mi,ci,pi,42,out chain,out ms))throw new Exception("PresentMon v1 header/row regression");test.Accept(chain,ms);}
   if(test.Snapshot().Count!=25)throw new Exception("PresentMon 25-frame regression");
   string rejectedChain;double rejectedMs;
   if(TryFrame(CSV("game.exe,43,0x123,DXGI,1,0,0,123456,0.1,16.7"),mi,ci,pi,42,out rejectedChain,out rejectedMs)||TryFrame(CSV("game.exe,42,0x123,DXGI,1,0,0,123456,0.1,NA"),mi,ci,pi,42,out rejectedChain,out rejectedMs))throw new Exception("PresentMon invalid/wrong PID regression");
  }
  FrameCapture f=new FrameCapture();f.Accept("main",10);f.Accept("main",20);f.Accept("main",60);f.Accept("secondary",5);
  FrameWindow w=f.Snapshot();
  if(w.Chain!="main"||w.Count!=3||w.P95!=60||w.P99!=60||w.Slow33!=1||w.Slow50!=1||Math.Abs(w.Fps-100.0/3.0)>0.01||f.Snapshot().Count!=0)throw new Exception("Frame statistics");
 }
 public FrameWindow Snapshot(){
  lock(gate){
   FrameWindow f=new FrameWindow();List<double> best=null;
   foreach(var kv in intervals)if(best==null||kv.Value.Count>best.Count){best=kv.Value;f.Chain=kv.Key;}
   if(best!=null&&best.Count>0){best.Sort();f.Count=best.Count;double sum=0;foreach(double x in best){sum+=x;if(x>=33.333333)f.Slow33++;if(x>=50)f.Slow50++;}
    f.Fps=sum>0?1000.0*best.Count/sum:Double.NaN;f.P95=Percentile(best,.95);f.P99=Percentile(best,.99);f.Max=best[best.Count-1];}
   intervals.Clear();return f;
  }
 }
 void Accept(string chain,double ms){lock(gate){List<double> list;if(!intervals.TryGetValue(chain,out list)){list=new List<double>();intervals.Add(chain,list);}list.Add(ms);long n;totals.TryGetValue(chain,out n);totals[chain]=n+1;Interlocked.Increment(ref Frames);}}
 static ProcessStartInfo PSI(string exe,string args){return new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};}
 public void Run(Session s){
  string name="SHUVI_"+Guid.NewGuid().ToString("N");string raw=BasePath+"-frames.csv";string err=BasePath+"-presentmon.txt";
  Process p=null;StreamWriter output=null,errors=null;bool header=false;int mi=-1,ci=-1,pi=-1;string callbackError=null;int pending=0;bool forced=false,started=false,clean=false;
  try{
   output=new StreamWriter(raw,false,new System.Text.UTF8Encoding(true));output.AutoFlush=false;
   errors=new StreamWriter(err,false,new System.Text.UTF8Encoding(true));errors.AutoFlush=true;
   errors.WriteLine("Owned ETW session: "+name);p=new Process();p.StartInfo=PSI(Exe,"--process_id "+Pid+" --session_name "+name+" --output_stdout --no_console_stats --v1_metrics --qpc_time --timed "+s.Seconds+" --terminate_after_timed");
   p.OutputDataReceived+=delegate(object sender,DataReceivedEventArgs e){
    if(e.Data==null)return;
    try{
     string line=e.Data.TrimStart('\uFEFF');string[] cols=CSV(line);
     if(!header){
      mi=Column(cols,"MsBetweenPresents");ci=Column(cols,"SwapChainAddress");pi=Column(cols,"ProcessID");
      if(mi<0||ci<0||pi<0){lock(errors){errors.WriteLine("STDOUT (not recognized as frame header): "+line);}return;}
      header=true;output.WriteLine(line);output.Flush();Status="Capturing PID "+Pid;return;
     }
     int required=Math.Max(mi,Math.Max(ci,pi));if(cols.Length<=required)return;
     int pid;double ms;
     if(!Int32.TryParse(cols[pi],out pid)||pid!=Pid)return;
     output.WriteLine(line);if(++pending>=128){output.Flush();pending=0;}
     string chain;if(TryFrame(cols,mi,ci,pi,Pid,out chain,out ms))Accept(chain,ms);
    }catch(Exception ex){callbackError=ex.Message;s.Fail("Frame capture",ex);}
   };
   p.ErrorDataReceived+=delegate(object sender,DataReceivedEventArgs e){if(e.Data!=null)try{lock(errors){errors.WriteLine(e.Data);}}catch(Exception ex){s.Fail("Frame capture log",ex);}};
   if(!p.Start())throw new Exception("PresentMon did not start.");started=true;p.BeginOutputReadLine();p.BeginErrorReadLine();Status="Waiting for target presents";
   while(s.Live&&!p.HasExited)Thread.Sleep(100);
   if(!p.HasExited){
    // Give timed capture a moment to finish, then stop only the uniquely named owned ETW session.
    if(!p.WaitForExit(700)){
     using(Process terminator=Process.Start(new ProcessStartInfo(Exe,"--terminate_existing_session --session_name "+name){UseShellExecute=false,CreateNoWindow=true})){
      if(!terminator.WaitForExit(3500)){terminator.Kill();terminator.WaitForExit(1000);}
     }
    }
    if(!p.WaitForExit(2500)){p.Kill();if(!p.WaitForExit(1000))throw new Exception("PresentMon could not be stopped.");forced=true;Status="Forced collector exit; ETW cleanup not confirmed";}
   }
   p.WaitForExit(); // drain asynchronous output before closing files
   if(callbackError!=null)throw new Exception(callbackError);
   int exit=p.ExitCode;
   if(!header)throw new Exception("PresentMon CSV header not recognized or missing. See "+Path.GetFileName(err));
   if(Interlocked.Read(ref Frames)==0)throw new Exception("No valid frame records. Check PID, administrator privileges, and PresentMon version. See "+Path.GetFileName(err));
   if(forced)throw new Exception("PresentMon forced exit; ETW cleanup not confirmed. Session: "+name);
   if(exit!=0)throw new Exception("PresentMon exited with code "+exit+". See "+Path.GetFileName(err));
   if(s.Live)throw new Exception("PresentMon exited before the requested capture duration.");
   Status="Capture complete ("+Interlocked.Read(ref Frames)+" valid intervals)";clean=true;
  }finally{
   if(p!=null){try{if(!p.HasExited){p.Kill();p.WaitForExit(1000);}}catch{}p.Dispose();}
   if(started&&!clean){
    try{string logman=Path.Combine(Environment.SystemDirectory,"logman.exe");using(var cleanup=Process.Start(new ProcessStartInfo(logman,"stop "+name+" -ets"){UseShellExecute=false,CreateNoWindow=true})){
     if(!cleanup.WaitForExit(3000)){cleanup.Kill();cleanup.WaitForExit(1000);if(errors!=null)errors.WriteLine("Owned ETW cleanup timed out: "+name);}
     else if(errors!=null)errors.WriteLine("Owned ETW cleanup exit: "+cleanup.ExitCode+" (nonzero may mean already stopped): "+name);
    }}catch(Exception e){if(errors!=null)errors.WriteLine("Owned ETW cleanup not confirmed: "+e.Message);}
   }

   if(output!=null)output.Dispose();if(errors!=null)errors.Dispose();
  }
 }
}

internal sealed class Session {
 public volatile bool Stop;public bool UserStopRequested;
 public volatile bool ThermalLimitReached;public volatile bool ThermalReady;public volatile ThermalReading Temperature;
 public volatile ExtraSample Extra;public volatile string IOStatus="Starting",NvidiaStatus="Starting";public bool Nvidia;
 public volatile int WheaHistoryCount,WheaSessionCount,WheaSessionScans;public volatile PerfSample Performance;public volatile string ThermalStatus="OFF",DiagnosticStatus="Starting",MetadataStatus="OK",WheaStatus="Scanning";public string BasePath;
 public CoreMap[] Affinity;public NvidiaTarget GpuTarget;public bool Vram;public bool HasLoad{get{return CPU||RAM||GPU||Disk||Vram;}}
 public bool Guard,Capture,SensorMode;public string Root;public int CpuLimit,GpuLimit;public FrameCapture Frames;
 public volatile bool Failed;
 public int Workers, RamMiB, Layers, Seconds; public bool CPU,RAM,GPU,Disk,Pulse;
 public string DiskFolder, TempFile, Error="";
 public long VramPasses,VramErrors;public long DiskOps, DiskBytes, DiskTicks, DiskMax, GpuFrames, GpuTicks, GpuMax, RamErrors, CpuRounds, RamPasses;
 public int RamAllocated;
 public readonly Stopwatch Clock=Stopwatch.StartNew();public readonly DateTime StartTime=DateTime.Now;
 public readonly List<Thread> Threads=new List<Thread>();
 readonly object gate=new object();
 public void Fail(string module,Exception ex) { lock(gate) { if(!Failed) Error=module+": "+ex.Message; Failed=true; Stop=true; } }
 public bool High { get { return !Pulse || ((int)Clock.Elapsed.TotalSeconds/5)%2==0; } }
 public bool Live { get { return !Stop && Clock.Elapsed.TotalSeconds<Seconds; } }
 public void Spawn(string module,Action fn,bool sta) {
  Thread t=new Thread(delegate(){try { fn(); } catch(Exception e){ Fail(module,e); }}); t.IsBackground=true; t.Name=module;
  if(sta)t.SetApartmentState(ApartmentState.STA); Threads.Add(t);t.Start();
 }
 public static void Max(ref long dest,long value){ long old; do{old=Interlocked.Read(ref dest);if(old>=value)return;}while(Interlocked.CompareExchange(ref dest,value,old)!=old); }
 void SpawnLoad(string module,Action fn,bool sta){Spawn(module,delegate(){while(Live&&Guard&&HasLoad&&!ThermalReady)Thread.Sleep(50);if(Live)fn();},sta);}
 public void Start(){
  Spawn("Disk/paging counters",delegate(){ExtraDiagnostics.Run(this);},false);if(Nvidia)Spawn("NVIDIA telemetry",delegate(){ExtraDiagnostics.Nvidia(this);},false);else NvidiaStatus="OFF";
  Spawn("Windows counters",delegate(){HardwareDiagnostics.Run(this);},false);
  Spawn("System metadata",delegate(){Thread meta=new Thread(delegate(){HardwareDiagnostics.Machine(this);});meta.IsBackground=true;meta.Start();if(!meta.Join(8000))MetadataStatus="System metadata query timed out; file may be partial";},false);
  Spawn("WHEA events",delegate(){HardwareDiagnostics.Events(this);},false);
  if(Guard){ThermalStatus="CHECKING";Spawn("Thermal guard",delegate(){ThermalGuard.Run(this);},false);if(HasLoad)Spawn("Thermal watchdog",delegate(){ThermalGuard.Watch(this);},false);}
  if(Capture)SpawnLoad("Frame capture",delegate(){Frames.Run(this);},false);
  if(CPU)for(int n=0;n<Workers;n++){CoreMap target=Affinity==null?null:Affinity[n%Affinity.Length];SpawnLoad("CPU",delegate(){if(target!=null)CoreMap.Pin(target);CpuWork();},false);}
  if(RAM)SpawnLoad("RAM",RamWork,false);
  if(Disk)SpawnLoad("DISK",DiskWork,false);
  if(GPU||Vram)SpawnLoad("GPU",delegate(){GpuWork.Run(this);},true);
 }
 void CpuWork(){
  double a=0.125;
  while(Live){if(!High){Thread.Sleep(20);continue;}
   for(int i=0;i<5000;i++)a=Math.Sqrt(a+1.0001)+Math.Sin(a*0.23)*0.1;
   if(Double.IsNaN(a)||Double.IsInfinity(a))throw new Exception("Non-finite calculation");
   uint check=0x12345678U;for(int i=0;i<16384;i++)check=unchecked(check*1664525U+1013904223U);if(check!=0x7B559678U)throw new Exception("CPU integer reference mismatch");
   Interlocked.Increment(ref CpuRounds);
  }
 }
 void RamWork(){
  List<byte[]> blocks=new List<byte[]>(); const int size=16*1024*1024;
  try {
   for(int i=0;i<RamMiB/16 && Live;i++){
    if(Native.Memory().available<2UL*1024*1024*1024)throw new Exception("Available RAM below 2 GiB reserve");
    blocks.Add(new byte[size]); Interlocked.Add(ref RamAllocated,16);
    // Commit physical pages as each block is reserved.
    byte[] p=blocks[blocks.Count-1];for(int j=0;j<p.Length;j+=4096)p[j]=1;
   }
   int pass=0;
   while(Live){
    if(!High){Thread.Sleep(20);continue;}
    bool complete=true;
    for(int k=0;k<blocks.Count;k++){
     if(!Live||!High){complete=false;break;}byte[] b=blocks[k];byte seed=(byte)(pass+k*37);
     for(int j=0;j<b.Length;j++)b[j]=(byte)(seed+j+(j>>13));
    }
    if(!complete)continue;
    // All blocks written first; verify in the same order to reduce hot-cache reuse.
    for(int k=0;k<blocks.Count;k++){
     if(!Live||!High){complete=false;break;}byte[] b=blocks[k];byte seed=(byte)(pass+k*37);
     for(int j=0;j<b.Length;j++)if(b[j]!=(byte)(seed+j+(j>>13))){Interlocked.Increment(ref RamErrors);throw new Exception("RAM pattern mismatch at block "+k+" byte "+j);}
    }
    if(complete){pass++;Interlocked.Increment(ref RamPasses);}
   }
  } finally {blocks.Clear();Interlocked.Exchange(ref RamAllocated,0);}
 }
 void DiskWork(){
  const int block=1024*1024, count=128;
  string file=Path.Combine(DiskFolder,"SHUVI-test-"+Guid.NewGuid().ToString("N")+".tmp");TempFile=file;
  byte[] data=new byte[block];new Random(1531).NextBytes(data);bool created=false;
  try{
   using(FileStream f=new FileStream(file,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,block,FileOptions.WriteThrough|FileOptions.DeleteOnClose)){
    created=true;f.SetLength((long)block*count); int i=0;Random r=new Random(937);
    while(Live){
     if(!High){Thread.Sleep(30);continue;}
     int pos=i<count?i:r.Next(count);bool write=i<count||i%4==0;
     long t=Stopwatch.GetTimestamp();f.Position=(long)pos*block;
     if(write){f.Write(data,0,data.Length);f.Flush(true);}else{int got=0;while(got<block){int k=f.Read(data,got,block-got);if(k==0)throw new EndOfStreamException();got+=k;}}
     long dt=Stopwatch.GetTimestamp()-t;Interlocked.Add(ref DiskTicks,dt);Interlocked.Increment(ref DiskOps);Interlocked.Add(ref DiskBytes,block);Max(ref DiskMax,dt);i++;
    }
   }
  } finally {if(created&&File.Exists(file))File.Delete(file);}
 }
}
internal sealed class GpuWork {
 [DllImport("d3d9.dll")] static extern IntPtr Direct3DCreate9(uint version);
 [StructLayout(LayoutKind.Sequential)] struct PP {public uint width,height,format,count,multi,multiQuality,swap;public IntPtr wnd;public int windowed,depth;public uint depthFormat,flags,refresh,interval;}
 [StructLayout(LayoutKind.Sequential)] struct Vertex {public float x,y,z,rhw;public uint color;public Vertex(float X,float Y,uint C){x=X;y=Y;z=0.5f;rhw=1;color=C;}}
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Ansi)] struct AdapterId {
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=512)] public string Driver;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=512)] public string Description;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string DeviceName;
  public long DriverVersion;public uint VendorId,DeviceId,SubSysId,Revision;public Guid DeviceIdentifier;public uint WHQLLevel;
 }
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate uint AdapterCount(IntPtr p);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int AdapterIdentifier(IntPtr p,uint adapter,uint flags,IntPtr identifier);
 static AdapterId GetAdapter(IntPtr d3d,uint ordinal){
  IntPtr buf=Marshal.AllocHGlobal(Marshal.SizeOf(typeof(AdapterId)));
  try{OK(Fn<AdapterIdentifier>(d3d,5)(d3d,ordinal,0,buf),"GetAdapterIdentifier");return (AdapterId)Marshal.PtrToStructure(buf,typeof(AdapterId));}
  finally{Marshal.FreeHGlobal(buf);}
 }
 // Search all D3D9 entries; multiple monitor entries for one physical GPU are normal.
 public static NvidiaTarget SelectProtectedTarget(){
  var rows=NvidiaTarget.Parse(ExistingNvidia.Query(NvidiaTarget.Fields));
  IntPtr d3d=Direct3DCreate9(32);if(d3d==IntPtr.Zero)throw new Exception("Direct3DCreate9 failed");
  var names=new List<string>();
  try{
   uint count=Fn<AdapterCount>(d3d,4)(d3d);
   for(uint i=0;i<count;i++){
    AdapterId id=GetAdapter(d3d,i);
    names.Add(id.Description+" ["+id.VendorId.ToString("X4")+":"+id.DeviceId.ToString("X4")+"/"+id.SubSysId.ToString("X8")+"]");
    var target=NvidiaTarget.Match(rows,id.VendorId,id.DeviceId,id.SubSysId);
    if(target!=null&&ThermalReading.Valid(target.Temperature)){target.Description=id.Description;return target;}
   }
   var nv=new List<string>();foreach(var row in rows)nv.Add(row.Pci.ToString("X8")+"/"+row.Subsystem.ToString("X8")+" temp="+(ThermalReading.Valid(row.Temperature)?LogText.N(row.Temperature):"N/A"));
   throw new Exception("No unique NVIDIA PCI/subsystem + temperature match. D3D9: "+String.Join("; ",names.ToArray())+" | NVIDIA: "+String.Join("; ",nv.ToArray()));
  }finally{Fn<Release>(d3d,2)(d3d);}
 }
 static uint FindTargetOrdinal(IntPtr d3d,NvidiaTarget target,out AdapterId adapter){
  if(target!=null){uint count=Fn<AdapterCount>(d3d,4)(d3d);
   for(uint i=0;i<count;i++){AdapterId id=GetAdapter(d3d,i);
    if(id.VendorId==(target.Pci&0xffff)&&id.DeviceId==(target.Pci>>16)&&id.SubSysId==target.Subsystem){adapter=id;return i;}
   }
  }
  throw new Exception("Matched NVIDIA D3D9 adapter no longer present");
 }
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int CreateDevice(IntPtr p,uint adapter,uint type,IntPtr hwnd,uint flags,ref PP pp,out IntPtr dev);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate uint Release(IntPtr p);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Simple(IntPtr p);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int State(IntPtr p,uint state,uint value);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Fvf(IntPtr p,uint fvf);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Clear(IntPtr p,uint count,IntPtr rect,uint flags,uint color,float z,uint stencil);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Draw(IntPtr p,uint type,uint count,IntPtr data,uint stride);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Present(IntPtr p,IntPtr a,IntPtr b,IntPtr wnd,IntPtr dirty);
 static T Fn<T>(IntPtr p,int n) where T:class {IntPtr v=Marshal.ReadIntPtr(p);return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(v,n*IntPtr.Size),typeof(T)) as T;}
 [StructLayout(LayoutKind.Sequential)] struct Rect {public int L,T,R,B;}
 [StructLayout(LayoutKind.Sequential)] struct LockedRect {public int Pitch;public IntPtr Bits;}
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int CreateRT(IntPtr p,uint w,uint h,uint fmt,uint multisample,uint quality,int lockable,out IntPtr surface,IntPtr shared);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int CreatePlain(IntPtr p,uint w,uint h,uint fmt,uint pool,out IntPtr surface,IntPtr shared);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Fill(IntPtr p,IntPtr surface,ref Rect rect,uint color);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int CopyRT(IntPtr p,IntPtr src,IntPtr dst);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Lock(IntPtr surface,out LockedRect result,IntPtr rect,uint flags);
 sealed class VramProbe:IDisposable {
  const int Width=2048,Height=2048;readonly IntPtr dev;readonly IntPtr[] surfaces=new IntPtr[8];IntPtr readback;readonly int[] row=new int[Width];int pass;
  public VramProbe(IntPtr device){
   dev=device;try{var create=Fn<CreateRT>(dev,28);for(int i=0;i<surfaces.Length;i++)OK(create(dev,Width,Height,21,0,0,0,out surfaces[i],IntPtr.Zero),"VRAM CreateRenderTarget");
    OK(Fn<CreatePlain>(dev,36)(dev,Width,Height,21,2,out readback,IntPtr.Zero),"VRAM readback allocation");
   }catch{Dispose();throw;}
  }
  static uint Pixel(int pass,int index,int part){return 0xff000000U|((uint)unchecked(pass*1315423911+index*27182819+part*314159) & 0xffffffU);}
  public void Step(Session s){
   var fill=Fn<Fill>(dev,35);var copy=Fn<CopyRT>(dev,32);
   for(int i=0;i<surfaces.Length;i++){if(!s.Live||!s.High)return;
    for(int part=0;part<4;part++){Rect r=new Rect{L=(part%2)*1024,T=(part/2)*1024,R=(part%2+1)*1024,B=(part/2+1)*1024};OK(fill(dev,surfaces[i],ref r,Pixel(pass,i,part)),"VRAM ColorFill");}
   }
   for(int i=0;i<surfaces.Length;i++){if(!s.Live||!s.High)return;
    OK(copy(dev,surfaces[i],readback),"VRAM GetRenderTargetData");LockedRect lr;
    OK(Fn<Lock>(readback,13)(readback,out lr,IntPtr.Zero,0x10),"VRAM LockRect");try{
     if(lr.Pitch<Width*4||lr.Bits==IntPtr.Zero)throw new Exception("Invalid readback pitch");
     for(int y=0;y<Height;y++){if(!s.Live||!s.High)return;Marshal.Copy(IntPtr.Add(lr.Bits,y*lr.Pitch),row,0,Width);
      for(int x=0;x<Width;x++)if(unchecked((uint)row[x])!=Pixel(pass,i,(y>=1024?2:0)+(x>=1024?1:0))){Interlocked.Increment(ref s.VramErrors);throw new Exception("GPU memory readback mismatch: surface "+i+" x "+x+" y "+y);}
     }
    }finally{OK(Fn<Simple>(readback,14)(readback),"VRAM UnlockRect");}
   }
   pass++;Interlocked.Increment(ref s.VramPasses);
  }
  public void Dispose(){foreach(IntPtr p in surfaces)if(p!=IntPtr.Zero)Fn<Release>(p,2)(p);if(readback!=IntPtr.Zero)Fn<Release>(readback,2)(readback);}
 }
 static void OK(int hr,string op){if(hr<0)throw new Exception(op+" HRESULT 0x"+hr.ToString("X8"));}
 public static void Run(Session s){
  IntPtr d3d=IntPtr.Zero,dev=IntPtr.Zero;GCHandle pin=new GCHandle();VramProbe probe=null;
  using(Form f=new Form()){
   f.Text="SHUVI | Direct3D 9 hardware fill workload";f.ClientSize=new Size(960,540);f.FormBorderStyle=FormBorderStyle.FixedToolWindow;f.StartPosition=FormStartPosition.Manual;f.Location=new Point(30,30);
   f.FormClosing+=delegate(object sender,FormClosingEventArgs e){s.Stop=true;};f.Show();Application.DoEvents();
   try{
    d3d=Direct3DCreate9(32);if(d3d==IntPtr.Zero)throw new Exception("Direct3DCreate9 failed");
    uint ordinal=0;
    if(s.Guard){
     AdapterId selected;ordinal=FindTargetOrdinal(d3d,s.GpuTarget,out selected);
     // Create the device from the same enumerated instance, on its matching monitor.
     foreach(Screen screen in Screen.AllScreens)if(String.Equals(screen.DeviceName,selected.DeviceName,StringComparison.OrdinalIgnoreCase)){f.Location=new Point(screen.WorkingArea.Left+30,screen.WorkingArea.Top+30);break;}
     if(!s.Live)return;
    }
    PP pp=new PP();pp.width=1280;pp.height=720;pp.format=0;pp.count=1;pp.swap=1;pp.wnd=f.Handle;pp.windowed=1;pp.interval=0x80000000;
    OK(Fn<CreateDevice>(d3d,16)(d3d,ordinal,1,f.Handle,0x40,ref pp,out dev),"HAL device creation");
    var state=Fn<State>(dev,57);var begin=Fn<Simple>(dev,41);var end=Fn<Simple>(dev,42);var clear=Fn<Clear>(dev,43);var draw=Fn<Draw>(dev,83);var present=Fn<Present>(dev,17);
    OK(state(dev,7,0),"Z disable");OK(state(dev,22,1),"Cull none");OK(state(dev,27,1),"Alpha blend");OK(state(dev,19,5),"Source blend");OK(state(dev,20,6),"Destination blend");OK(state(dev,137,0),"Lighting disable");
    OK(Fn<Fvf>(dev,89)(dev,0x44),"XYZRHW diffuse FVF");
    Vertex[] v=new Vertex[s.Layers*6];Random r=new Random(42);
    for(int i=0;i<s.Layers;i++){uint c=0x28000000U|(uint)r.Next(0x1000000);int n=i*6;v[n]=new Vertex(-0.5f,-0.5f,c);v[n+1]=new Vertex(1279.5f,-0.5f,c);v[n+2]=new Vertex(-0.5f,719.5f,c);v[n+3]=v[n+2];v[n+4]=v[n+1];v[n+5]=new Vertex(1279.5f,719.5f,c);}
    pin=GCHandle.Alloc(v,GCHandleType.Pinned);if(s.Vram)probe=new VramProbe(dev);
    while(s.Live&&!f.IsDisposed){
     Application.DoEvents();if(!s.Live||f.IsDisposed)break;if(!s.High){Thread.Sleep(30);continue;}
     if(probe!=null)probe.Step(s);if(!s.Live||!s.High)continue;if(!s.GPU){Thread.Yield();continue;}
     long t=Stopwatch.GetTimestamp();
     OK(clear(dev,0,IntPtr.Zero,1,0xff151b30,1,0),"Clear");OK(begin(dev),"BeginScene");
     OK(draw(dev,4,(uint)(s.Layers*2),pin.AddrOfPinnedObject(),20),"DrawPrimitiveUP");OK(end(dev),"EndScene");
     OK(present(dev,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero),"Present");
     long dt=Stopwatch.GetTimestamp()-t;Interlocked.Increment(ref s.GpuFrames);Interlocked.Add(ref s.GpuTicks,dt);Session.Max(ref s.GpuMax,dt);
     Thread.Yield();
    }
   }finally{if(probe!=null)probe.Dispose();if(pin.IsAllocated)pin.Free();if(dev!=IntPtr.Zero)Fn<Release>(dev,2)(dev);if(d3d!=IntPtr.Zero)Fn<Release>(d3d,2)(d3d);}
  }
 }
}
internal sealed class Dashboard:Form{
 readonly string root;readonly CheckBox cpu=new CheckBox(),ram=new CheckBox(),gpu=new CheckBox(),disk=new CheckBox(),pulse=new CheckBox();
 readonly CheckBox guard=new CheckBox(), capture=new CheckBox();readonly NumericUpDown cpuLimit=new NumericUpDown(),gpuLimit=new NumericUpDown(),gamePid=new NumericUpDown();readonly Button gameOnly=new Button();readonly CheckBox vram=new CheckBox(),nvidia=new CheckBox();readonly ComboBox affinity=new ComboBox();readonly List<CoreMap> coreChoices=new List<CoreMap>();
 readonly NumericUpDown threads=new NumericUpDown(),memory=new NumericUpDown(),layers=new NumericUpDown(),seconds=new NumericUpDown();
 readonly TextBox folder=new TextBox(),report=new TextBox();readonly Button start=new Button(),stop=new Button(),browse=new Button(),logs=new Button(),reportKo=new Button(),reportEn=new Button();
 readonly Label status=new Label();readonly ComboBox language=new ComboBox(),sensorMode=new ComboBox();readonly Button driverSetup=new Button();readonly Dictionary<Control,string> controlEnglish=new Dictionary<Control,string>();bool korean=true;string statusEnglish="",reportEnglish="";readonly ProgressBar progress=new ProgressBar();readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
 Session s;StreamWriter log,sensorLog;Thread reportWorker;volatile string analysisStatus;long lastSensorStamp;string logPath,lastReportBase;bool finalCompleted;double recordedElapsed;long[] prevCpu;long prevDiskBytes,prevDiskOps,prevDiskTicks,prevGpuFrames,prevGpuTicks;double prevElapsed;bool closing;
 public Dashboard(string path){
  root=path;Text="SHUVI | LoadKit v0.9.2";ClientSize=new Size(790,940);MinimumSize=new Size(810,630);AutoScroll=true;StartPosition=FormStartPosition.CenterScreen;Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(244,245,250);
  // The same icon is embedded in both the executable and the managed resources.
  using(Stream iconStream=typeof(Dashboard).Assembly.GetManifestResourceStream("Shuvi.App.ico")){
   if(iconStream!=null){using(var brandIcon=new Icon(iconStream)){Icon=(Icon)brandIcon.Clone();}}
  }
  Label title=new Label();title.Text="SHUVI   /   Integrated LoadKit";title.Font=new Font("Segoe UI",19,FontStyle.Bold);title.ForeColor=Color.FromArgb(68,47,140);title.SetBounds(22,14,555,40);Controls.Add(title);
  language.DropDownStyle=ComboBoxStyle.DropDownList;language.SetBounds(610,20,155,30);language.Items.Add("한국어");language.Items.Add("English");Controls.Add(language);
  Label hint=new Label();hint.Text="CPU / RAM / Direct3D 9 / Disk   |   independent or combined stress";hint.SetBounds(24,60,740,28);Controls.Add(hint);
  AddCheck(cpu,"CPU workers",24,100,false);cpu.Width=175;AddNum(threads,1,Environment.ProcessorCount,Math.Max(1,Environment.ProcessorCount-2),210,100);
  AddCheck(ram,"RAM (MiB)",24,137,false);ram.Width=175;AddNum(memory,16,32768,512,210,137);memory.Increment=16;
  AddCheck(gpu,"GPU (blend layers)",390,100,false);gpu.Width=200;AddNum(layers,8,512,64,611,100);layers.Increment=8;
  AddCheck(disk,"Disk (128 MiB scratch)",390,137,false);
  Label dur=new Label();dur.Text="Duration (sec)";dur.SetBounds(24,178,180,28);Controls.Add(dur);AddNum(seconds,10,900,60,210,175);
  AddCheck(pulse,"Pulse: 5 sec on / off",390,175,false);
  Label dl=new Label();dl.Text="Disk test folder";dl.SetBounds(24,222,160,25);Controls.Add(dl);
  folder.Text=Path.GetTempPath();folder.SetBounds(185,219,465,30);Controls.Add(folder);
  browse.Text="Browse";browse.SetBounds(660,219,105,30);Controls.Add(browse);browse.Click+=delegate{using(FolderBrowserDialog d=new FolderBrowserDialog()){d.SelectedPath=folder.Text;if(d.ShowDialog()==DialogResult.OK)folder.Text=d.SelectedPath;}};
  Label modeLabel=new Label();modeLabel.Text="Sensor mode";modeLabel.SetBounds(24,263,150,28);Controls.Add(modeLabel);
  sensorMode.DropDownStyle=ComboBoxStyle.DropDownList;sensorMode.SetBounds(180,260,300,30);Controls.Add(sensorMode);sensorMode.Items.Add("Portable (driverless)");sensorMode.Items.Add("Installed CPU sensor (PawnIO)");sensorMode.SelectedIndex=0;
  driverSetup.Text="Driver setup";driverSetup.SetBounds(490,260,275,30);Controls.Add(driverSetup);driverSetup.Click+=delegate{DriverSetup();};
  AddCheck(guard,"Auto temperature guard",24,306,true);guard.Width=200;
  Label cl=new Label();cl.Text="CPU limit (C)";cl.SetBounds(235,307,120,28);Controls.Add(cl);AddNum(cpuLimit,50,95,90,360,304);
  Label gl=new Label();gl.Text="GPU limit (C)";gl.SetBounds(500,307,130,28);Controls.Add(gl);AddNum(gpuLimit,45,90,85,640,304);
  AddCheck(capture,"Capture game frames",24,357,false);
  Label pidLabel=new Label();pidLabel.Text="Game PID";pidLabel.SetBounds(235,357,94,28);Controls.Add(pidLabel);AddNum(gamePid,0,Int32.MaxValue,0,340,354);
  gameOnly.Text="Game only preset";gameOnly.SetBounds(490,354,275,30);Controls.Add(gameOnly);gameOnly.Click+=delegate{GamePreset();gamePid.Focus();};
  Label affLabel=new Label();affLabel.Text="CPU affinity";affLabel.SetBounds(24,394,125,25);Controls.Add(affLabel);
  affinity.DropDownStyle=ComboBoxStyle.DropDownList;affinity.SetBounds(150,390,270,30);Controls.Add(affinity);affinity.Items.Add("Unrestricted");
  try{coreChoices.AddRange(CoreMap.Read().Values);coreChoices.Sort(delegate(CoreMap a,CoreMap b){int x=a.Group.CompareTo(b.Group);return x!=0?x:a.Logical.CompareTo(b.Logical);});}catch{}
  if(coreChoices.Count>0){affinity.Items.Add("Fast efficiency class");affinity.Items.Add("Efficient class");foreach(var c in coreChoices)affinity.Items.Add(c);}
  affinity.SelectedIndex=0;
  AddCheck(vram,"VRAM readback 128 MiB",435,390,false);AddCheck(nvidia,"NVIDIA PCIe telemetry",24,427,false);
  start.Text="START";start.BackColor=Color.FromArgb(99,76,180);start.ForeColor=Color.White;start.FlatStyle=FlatStyle.Flat;start.SetBounds(24,465,145,40);Controls.Add(start);start.Click+=delegate{Begin();};
  stop.Text="STOP";stop.SetBounds(180,465,145,40);stop.Enabled=false;Controls.Add(stop);stop.Click+=delegate{if(s!=null){s.UserStopRequested=true;s.Stop=true;}};
  reportKo.Text="Report (한국어)";reportKo.SetBounds(333,465,138,40);reportKo.Enabled=false;Controls.Add(reportKo);reportKo.Click+=delegate{OpenReport(true);};
  reportEn.Text="Report (EN)";reportEn.SetBounds(478,465,134,40);reportEn.Enabled=false;Controls.Add(reportEn);reportEn.Click+=delegate{OpenReport(false);};
  logs.Text="Open logs";logs.SetBounds(620,465,145,40);Controls.Add(logs);logs.Click+=delegate{try{Directory.CreateDirectory(Path.Combine(root,"logs"));Process.Start("explorer.exe",Path.Combine(root,"logs"));}catch(Exception e){MessageBox.Show(e.Message);}};
  progress.SetBounds(24,521,741,12);Controls.Add(progress);
  SetStatus("Idle — passive monitoring first. No new drivers or installation.");status.SetBounds(24,533,741,55);Controls.Add(status);
  report.Multiline=true;report.ReadOnly=true;report.ScrollBars=ScrollBars.Vertical;report.Font=new Font("Segoe UI",10);report.WordWrap=false;report.ScrollBars=ScrollBars.Both;report.BackColor=Color.White;report.SetBounds(24,595,741,390);Controls.Add(report);
  SetReport("Game only preset: passive recording; no new drivers or installation. Reports generated after STOP.\r\nEnter game PID from Task Manager > Details.\r\nWindows CPU/GPU counters and WHEA logging run independently.\r\nIn portable mode, CPU package temperature is unavailable; Game only preset enables optional NVIDIA telemetry.\r\nFor protected CPU/RAM/disk stress, select Installed CPU sensor and prepare PawnIO.\r\nManual unguarded stress requires explicit confirmation and is limited to 60 seconds.");
  foreach(Control c in Controls)if(c is Label||c is CheckBox||c is Button){if(c!=status)controlEnglish[c]=c.Text;}
  language.SelectedIndexChanged+=delegate{ApplyLanguage(language.SelectedIndex==0);};
  language.SelectedIndex=0;
  sensorMode.SelectedIndexChanged+=delegate{if(sensorMode.SelectedIndex==1)guard.Checked=true;UpdateSensorControls();};
  UpdateSensorControls();
  timer.Interval=1000;timer.Tick+=delegate{Tick();};
  FormClosing+=delegate(object sender,FormClosingEventArgs e){if(s!=null){e.Cancel=true;closing=true;s.UserStopRequested=true;s.Stop=true;SetStatus("Stopping workers before exit...");}};
 }
 static readonly Dictionary<string,string> KoreanControls=new Dictionary<string,string>{{"SHUVI   /   Integrated LoadKit","SHUVI   /   통합 진단 도구"},
{"CPU / RAM / Direct3D 9 / Disk   |   independent or combined stress","CPU / RAM / GPU / 디스크  |  개별 또는 통합 부하 시험"},
{"CPU workers","CPU 작업 스레드"},
{"RAM (MiB)","메모리 (MiB)"},
{"GPU (blend layers)","GPU 부하 단계"},
{"Disk (128 MiB scratch)","디스크 (128 MiB 임시)"},
{"Duration (sec)","시험 시간 (초)"},
{"Pulse: 5 sec on / off","5초 부하 / 5초 휴식"},
{"Disk test folder","디스크 시험 폴더"},
{"Browse","찾아보기"},
{"Existing GPU temp guard","GPU 자동 온도 보호"},
{"CPU temp: unavailable","CPU 온도: 미측정"},
{"Sensor mode","센서 모드"},{"Driver setup","드라이버 설치 안내"},{"Auto temperature guard","자동 온도 보호"},{"CPU limit (C)","CPU 온도 제한"},{"GPU limit (C)","GPU 온도 제한"},
{"No install","무설치"},
{"Capture game frames","게임 프레임 기록"},
{"Game PID","게임 PID"},
{"Game only preset","게임 기록 전용"},
{"CPU affinity","CPU 코어 지정"},
{"VRAM readback 128 MiB","VRAM 검사 128 MiB"},
{"NVIDIA PCIe telemetry","NVIDIA 상태 기록"},
{"START","시작"},
{"STOP","중지"},
{"Report (한국어)","한국어 보고서"},
{"Report (EN)","영어 보고서"},
{"Open logs","로그 열기"}};
 static readonly Dictionary<string,string> KoreanHints=new Dictionary<string,string>{{"Game only preset: passive recording; no new drivers or installation. Reports generated after STOP.","게임 기록 전용: 별도 설치나 드라이버 없이 기록합니다. 중지 후 보고서를 생성합니다."},
{"Enter game PID from Task Manager > Details.","작업 관리자 > 세부 정보에서 게임 PID를 확인하세요."},
{"Windows CPU/GPU counters and WHEA logging run independently.","Windows CPU/GPU 사용률과 WHEA 오류 기록을 별도로 수집합니다."},
{"In portable mode, CPU package temperature is unavailable; Game only preset enables optional NVIDIA telemetry.","게임 기록 전용은 선택형 NVIDIA 상태 기록을 켭니다. 무설치 모드에서는 CPU 패키지 온도를 측정할 수 없습니다."},
{"For protected CPU/RAM/disk stress, select Installed CPU sensor and prepare PawnIO.","CPU/RAM/디스크 보호 부하는 설치형 CPU 센서를 선택하고 PawnIO를 준비하세요."},
{"Manual unguarded stress requires explicit confirmation and is limited to 60 seconds.","온도 보호 없는 수동 부하는 명시적 확인이 필요하며 최대 60초입니다."}};
 static readonly Dictionary<string,string> KoreanLines=new Dictionary<string,string>{{"Matched GPU","보호 대상 GPU"},{"CPU busy","CPU 전체 사용률"},
{"Available RAM","사용 가능 RAM"},
{"RAM allocated","시험 메모리"},
{"Disk throughput","디스크 처리량"},
{"GPU submit FPS","GPU 제출 FPS"},
{"Sample interval","측정 간격"},
{"Temperature","온도"},
{"Thermal guard","온도 보호"},
{"Sensor status","센서 상태"},
{"CPU max thread","CPU 최대 스레드 사용률"},
{"GPU busiest engine","GPU 최대 엔진 사용률"},
{"Windows counters","Windows 카운터"},
{"WHEA","하드웨어 오류(WHEA)"},
{"Disk read/write","디스크 읽기/쓰기"},
{"Hard page reads/sec","초당 하드 페이지 읽기"},
{"NVIDIA telemetry","NVIDIA 상태"},
{"VRAM passes/errors","VRAM 검증/오류"},
{"Game capture","게임 기록"},
{"Game present FPS","게임 제출 FPS"},
{"Game present gaps","게임 프레임 간격"},
{"Log","로그"}};
 string T(string en,string ko){return korean?ko:en;}
 string LocalPanel(string raw){
  if(!korean)return raw;
  string[] lines=raw.Split(new[]{"\r\n"},StringSplitOptions.None);
  for(int i=0;i<lines.Length;i++){
   string translated;if(KoreanHints.TryGetValue(lines[i],out translated)){lines[i]=translated;continue;}
   foreach(var pair in KoreanLines){
    if(lines[i].StartsWith(pair.Key+"  ",StringComparison.Ordinal)){string tail=lines[i].Substring(pair.Key.Length).TrimStart();
     tail=tail.Replace(" | passes "," | 검증 횟수 ").Replace(" | errors "," | 오류 ").Replace(" | avg "," | 평균 ").Replace(" | max "," | 최대 ").Replace(" | age "," | 표본 경과 ").Replace(" | limits "," | 제한 ").Replace(" | fast class "," | 고성능 클래스 ").Replace(" | efficient class "," | 고효율 클래스 ").Replace(" | game "," | 게임 ").Replace(" | active "," | 활성 ").Replace(" | new "," | 신규 ").Replace("N/A","미측정");
     lines[i]=pair.Value+" : "+tail;break;}
   }
  }
  return String.Join("\r\n",lines);
 }
 string LocalStatus(string raw){
  if(!korean)return raw;
  string v=raw;
  string[,] pairs={{"Idle — passive monitoring first. No new drivers or installation.","대기 중 — 먼저 게임 기록을 시작하세요. 설치 및 새 드라이버 없음."},{"Running...","측정 중..."},{"Stopping workers before exit...","종료를 위해 측정 작업 중지 중..."},{"Generating bilingual reports","한·영 보고서 생성 중"},{"Customer reports saved","보고서 저장 완료"},{"Customer report error:","보고서 생성 오류:"},{"Incident analysis error:","구간 분석 오류:"},{"Stopped by user","사용자가 중지함"},{"Completed","완료"},{"FAILED —","실패 —"},{" | CSV saved."," | CSV 저장 완료."},{" | Log error:"," | 로그 오류:"},{"Stop game manually.","게임을 직접 종료하세요."},{"ERROR | ","오류 | "},{"STOPPING | ","중지 중 | "},{"RUN | ","측정 중 | "},{" | PASSIVE | "," | 기록 전용 | "},{" | SENSOR_CHECK | "," | 센서 확인 | "},{" | HIGH | "," | 부하 | "},{" | LOW | "," | 휴식 | "},{" | STOP | "," | 중지 | "}};
  for(int i=0;i<pairs.GetLength(0);i++)v=v.Replace(pairs[i,0],pairs[i,1]);return v;
 }
 void SetReport(string en){reportEnglish=en;report.Text=LocalPanel(en);}
 void SetStatus(string en){statusEnglish=en;status.Text=LocalStatus(en);}
 void ApplyLanguage(bool ko){
  korean=ko;SuspendLayout();
  try{
   foreach(var item in controlEnglish){string text;item.Key.Text=ko&&KoreanControls.TryGetValue(item.Value,out text)?text:item.Value;}
   int selected=affinity.SelectedIndex;affinity.BeginUpdate();
   try{affinity.Items[0]=T("Unrestricted","제한 없음");if(coreChoices.Count>0){affinity.Items[1]=T("Fast efficiency class","고성능 효율 클래스");affinity.Items[2]=T("Efficient class","고효율 클래스");}affinity.SelectedIndex=selected;}finally{affinity.EndUpdate();}
   int mode=sensorMode.SelectedIndex;sensorMode.Items[0]=T("Portable (driverless)","무설치 (드라이버 미사용)");sensorMode.Items[1]=T("Installed CPU sensor (PawnIO)","설치형 CPU 센서 (PawnIO)");sensorMode.SelectedIndex=mode;UpdateSensorControls();
   status.Text=LocalStatus(statusEnglish);report.Text=LocalPanel(reportEnglish);
  }finally{ResumeLayout(true);}
 }
 string AffinityRaw(){int i=affinity.SelectedIndex;return i==0?"Unrestricted":i==1?"Fast efficiency class":i==2?"Efficient class":affinity.Text;}
 public static void SelfTest(){
  using(var f=new Dashboard(Path.GetTempPath())){
   foreach(Control n in f.Controls)if(n is NumericUpDown){
    foreach(Control c in f.Controls)if(c!=n&&(c is Label||c is CheckBox||c is Button||c is NumericUpDown||c is ComboBox)&&c.Bounds.IntersectsWith(n.Bounds))throw new Exception("Input layout overlap: "+n.Bounds+" vs "+c.Text);
   }
   decimal t=f.threads.Value,m=f.memory.Value,g=f.gpuLimit.Value;int aff=f.affinity.SelectedIndex;
   if(f.start.Text!="시작"||!f.korean)throw new Exception("Korean GUI default");
   f.language.SelectedIndex=1;if(f.start.Text!="START"||f.korean||f.threads.Value!=t||f.memory.Value!=m||f.gpuLimit.Value!=g||f.affinity.SelectedIndex!=aff)throw new Exception("GUI language English / input preservation");
   f.sensorMode.SelectedIndex=1;f.language.SelectedIndex=0;if(f.sensorMode.SelectedIndex!=1||!f.cpuLimit.Enabled)throw new Exception("Sensor mode language preservation");f.GamePreset();if(f.cpuLimit.Enabled||f.sensorMode.SelectedIndex!=0||f.guard.Checked||!f.capture.Checked||!f.nvidia.Checked)throw new Exception("Game preset must enable telemetry and capture, disable sensor/guard");f.language.SelectedIndex=0;if(f.start.Text!="시작"||!f.korean||!f.report.Text.Contains("게임 기록 전용"))throw new Exception("GUI Korean switch");
  }
 }
 void OpenReport(bool ko){
  try{if(String.IsNullOrEmpty(lastReportBase))return;string path=lastReportBase+(ko?"-report-ko.html":"-report-en.html");if(!File.Exists(path))throw new Exception(T("Report not found.","보고서 파일이 없습니다."));Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}catch(Exception e){MessageBox.Show(e.Message,T("Report","보고서"));}
 }
 void AddCheck(CheckBox c,string t,int x,int y,bool b){c.Text=t;c.Checked=b;c.SetBounds(x,y,210,28);Controls.Add(c);}
 void AddNum(NumericUpDown n,int min,int max,int val,int x,int y){n.Minimum=min;n.Maximum=max;n.Value=val;n.SetBounds(x,y,125,28);n.TextAlign=HorizontalAlignment.Right;Controls.Add(n);n.BringToFront();}
 void GamePreset(){cpu.Checked=ram.Checked=gpu.Checked=disk.Checked=pulse.Checked=vram.Checked=false;sensorMode.SelectedIndex=0;guard.Checked=false;nvidia.Checked=true;capture.Checked=true;}
 void UpdateSensorControls(){cpuLimit.Enabled=start.Enabled&&sensorMode.SelectedIndex==1;}
 static bool IsAdmin(){try{using(var id=System.Security.Principal.WindowsIdentity.GetCurrent()){return new System.Security.Principal.WindowsPrincipal(id).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);}}catch{return false;}}
 void DriverSetup(){
  try{
   string setup=Path.Combine(root,"driver","PawnIO_setup.exe");
   bool offline=File.Exists(setup);
   if(MessageBox.Show(T("Optional mode only. Close games first. With customer consent install the official SIGNED edition only. Keep Windows security enabled. "+(offline?"Run the prepared installer?":"Open the official download page?"),"선택형 설치 모드 전용입니다. 게임을 종료하고 고객 동의 후 공식 서명 버전(Official edition)만 설치하세요. Windows 보안은 유지하세요. "+(offline?"준비된 설치 프로그램을 실행할까요?":"공식 다운로드 페이지를 열까요?")),T("Driver setup","드라이버 설치 안내"),MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
   if(offline){
    string hash=File.ReadAllText(Path.Combine(root,"driver","PawnIO.sha256")).Trim();
    if(!SensorHost.VerifyHash(setup,hash))throw new Exception(T("Driver installer integrity check failed.","드라이버 설치 파일 무결성 검사에 실패했습니다."));
    Process.Start(new ProcessStartInfo(setup){UseShellExecute=true,Verb="runas",WorkingDirectory=Path.GetDirectoryName(setup)});
   }else Process.Start(new ProcessStartInfo("https://pawnio.eu/"){UseShellExecute=true});
  }catch(Exception e){MessageBox.Show(e.Message);}
 }
 void Toggle(bool b){start.Enabled=b;stop.Enabled=!b;cpu.Enabled=ram.Enabled=gpu.Enabled=disk.Enabled=pulse.Enabled=b;threads.Enabled=memory.Enabled=layers.Enabled=seconds.Enabled=folder.Enabled=browse.Enabled=b;guard.Enabled=capture.Enabled=cpuLimit.Enabled=gpuLimit.Enabled=gamePid.Enabled=gameOnly.Enabled=vram.Enabled=nvidia.Enabled=affinity.Enabled=b;sensorMode.Enabled=driverSetup.Enabled=b;UpdateSensorControls();}
 void Begin(){
  try{
   // All unchecked = passive system monitoring.
   bool load=cpu.Checked||ram.Checked||gpu.Checked||disk.Checked||vram.Checked;
   if(sensorMode.SelectedIndex==0&&guard.Checked&&load&&(cpu.Checked||ram.Checked||disk.Checked))throw new Exception(T("Select Installed CPU sensor (PawnIO) for protected CPU/RAM/disk stress. Portable game recording remains available.","CPU/RAM/디스크 보호 부하는 설치형 CPU 센서(PawnIO)를 선택하세요. 무설치 게임 기록은 가능합니다."));
   NvidiaTarget gpuTarget=null;
   if(guard.Checked&&(gpu.Checked||vram.Checked)){
    try{gpuTarget=GpuWork.SelectProtectedTarget();}
    catch(Exception e){throw new Exception(T("GPU temperature protection could not match an NVIDIA adapter: ","GPU 온도 보호 대상 매칭에 실패했습니다: ")+e.Message);}
   }
   bool installed=sensorMode.SelectedIndex==1;
   if(installed){
    if(capture.Checked)throw new Exception(T("Use Portable mode for game capture. Close games before driver-backed stress.","게임 기록은 무설치 모드에서 진행하세요. 드라이버 기반 부하 시험 전 게임을 종료하세요."));
    if(!guard.Checked)throw new Exception(T("Installed sensor mode requires temperature protection.","설치형 센서 모드에서는 자동 온도 보호가 필수입니다."));
    if(!SensorHost.VerifyFiles(root))throw new Exception(T("SensorHost missing or file integrity failed. Rebuild the optional sensor package on the owner PC.","센서 프로그램이 없거나 무결성 검사에 실패했습니다. 본인 PC에서 BuildUSB-Sensors.cmd로 준비하세요."));
    if(!IsAdmin())throw new Exception(T("Restart LoadKit as administrator for installed CPU sensors.","설치형 CPU 센서를 사용하려면 LoadKit을 관리자 권한으로 다시 실행하세요."));
    if(MessageBox.Show(T("CPU sensors use the existing PawnIO driver. Close games and other monitoring tools. Continue?","기존 PawnIO 드라이버로 CPU 센서를 읽습니다. 게임과 다른 센서 프로그램을 종료한 후 진행하시겠습니까?"),T("Installed sensors","설치형 센서"),MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
   }
   if(!guard.Checked&&load){
    if(seconds.Value>60)throw new Exception(T("Manual unguarded stress is limited to 60 seconds.","온도 보호가 없는 수동 부하는 최대 60초로 제한됩니다."));
    if(MessageBox.Show(T("No automatic temperature protection. Do not run unattended. Keep a technician present and stop immediately if abnormal behavior occurs. Continue with this short manual test?","자동 온도 보호가 없습니다. 무인 상태로 실행하지 마세요. 기술자가 입회하고 이상 발생 즉시 중단해야 합니다. 짧은 수동 시험을 계속할까요?"),T("Unguarded stress","온도 보호 없는 부하"),MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
   }
   string pm=Path.Combine(root,"tools","PresentMon.exe");
   if(capture.Checked){
    bool admin=false;try{using(var identity=System.Security.Principal.WindowsIdentity.GetCurrent()){admin=new System.Security.Principal.WindowsPrincipal(identity).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);}}catch{}
    if(!admin&&MessageBox.Show(T("PresentMon ETW capture may require elevated permissions. Restart SHUVI LoadKit as administrator if capture fails. Continue without elevation?","프레임 기록에 관리자 권한이 필요할 수 있습니다. 기록 실패 시 관리자 권한으로 다시 실행하세요. 현재 권한으로 계속할까요?"),T("Capture permission","기록 권한"),MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
    if(gamePid.Value==0)throw new Exception(T("Enter the running game's PID (Task Manager > Details).","실행 중인 게임의 PID를 입력하세요 (작업 관리자 > 세부 정보)."));using(Process target=Process.GetProcessById((int)gamePid.Value)){if(target.HasExited)throw new Exception(T("Game process exited.","게임 프로세스가 종료되었습니다."));}if(!PortableFiles.VerifyPresentMon(pm))throw new Exception(T("Portable PresentMon absent or integrity check failed. Prepare the USB on your own PC first; this app never downloads it.","휴대용 PresentMon이 없거나 무결성 검사에 실패했습니다. 본인 PC에서 USB를 준비하세요. 고객 PC에서는 다운로드하지 않습니다."));}

   int mem=(int)memory.Value;Native.Mem m=Native.Memory();
   if(ram.Checked&&((ulong)mem*1048576UL>m.available/2 || (ulong)mem*1048576UL+2147483648UL>m.available || mem%16!=0))throw new Exception(T("RAM must be a multiple of 16 MiB and leave at least 2 GiB available; maximum 50% of available RAM.","RAM은 16 MiB 단위로 입력하고, 최소 2 GiB의 여유 메모리를 남겨야 합니다. 사용 가능 RAM의 최대 50%까지 시험할 수 있습니다."));
   string path=disk.Checked?Path.GetFullPath(folder.Text):Path.GetTempPath();
   if(disk.Checked){if(!Directory.Exists(path))throw new Exception(T("Choose an existing disk test folder.","존재하는 디스크 시험 폴더를 선택하세요."));DriveInfo di=new DriveInfo(Path.GetPathRoot(path));if(di.DriveType!=DriveType.Fixed||di.AvailableFreeSpace<3L*1024*1024*1024)throw new Exception(T("Use a fixed drive with at least 3 GiB free.","여유 공간이 3 GiB 이상인 고정 드라이브를 선택하세요."));if(MessageBox.Show(T("Disk test will repeatedly read/write a new 128 MiB temporary file in:\r\n","다음 위치에서 128 MiB 임시 파일을 반복 읽기/쓰기합니다:\r\n")+path+T("\r\nContinue?","\r\n계속할까요?"),T("Disk write confirmation","디스크 쓰기 확인"),MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;}
   Directory.CreateDirectory(Path.Combine(root,"logs"));logPath=Path.Combine(root,"logs","load-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".csv");
   log=new StreamWriter(logPath,false,new System.Text.UTF8Encoding(true));log.AutoFlush=true;lastSensorStamp=0;
   log.WriteLine("timestamp,elapsed_s,phase,cpu_enabled,ram_enabled,gpu_enabled,disk_enabled,vram_enabled,cpu_total_pct,available_ram_mib,ram_allocated_mib,ram_passes,ram_errors,cpu_rounds,disk_mib_s,disk_avg_ms,disk_max_ms,gpu_submit_fps,gpu_submit_avg_ms,gpu_submit_max_ms,sample_gap_ms,state,qpc_ticks,qpc_frequency,cpu_temp_c,gpu_temp_c,temp_sample_age_ms,thermal_guard,game_pid,frame_chain,game_present_count,game_present_fps,game_p95_ms,game_p99_ms,game_max_ms,game_ge_33ms,game_ge_50ms,game_capture_status,core_max_pct,fast_class_max_pct,efficient_class_max_pct,gpu_busiest_engine_pct,game_gpu_busiest_engine_pct,windows_counter_age_ms,windows_counter_status,thermal_status,whea_history_count,whea_session_count,whea_status,disk_read_max_ms,disk_write_max_ms,disk_active_max_pct,page_reads_sec,io_sample_age_ms,io_status,nvidia_status,vram_passes,vram_errors,fast_class_reported_mhz_min,fast_class_reported_mhz_max,efficient_class_reported_mhz_min,efficient_class_reported_mhz_max,fast_class_performance_pct_min,fast_class_performance_pct_max,efficient_class_performance_pct_min,efficient_class_performance_pct_max,logical_cpu_dpc_pct_max,logical_cpu_interrupt_pct_max,fast_class_active_reported_mhz_min,fast_class_active_reported_mhz_max,efficient_class_active_reported_mhz_min,efficient_class_active_reported_mhz_max,fast_class_active_performance_pct_min,fast_class_active_performance_pct_max,efficient_class_active_performance_pct_min,efficient_class_active_performance_pct_max,fast_class_active_logical_count,efficient_class_active_logical_count");
   prevCpu=Native.Cpu();prevDiskBytes=prevDiskOps=prevDiskTicks=prevGpuFrames=prevGpuTicks=0;prevElapsed=0;
   s=new Session{CPU=cpu.Checked,RAM=ram.Checked,GPU=gpu.Checked,Disk=disk.Checked,Pulse=pulse.Checked,Workers=(int)threads.Value,RamMiB=mem,Layers=(int)layers.Value,Seconds=(int)seconds.Value,DiskFolder=path,Guard=guard.Checked,Capture=capture.Checked,CpuLimit=(int)cpuLimit.Value,GpuLimit=(int)gpuLimit.Value};
   s.GpuTarget=gpuTarget;s.SensorMode=installed;s.Root=root;s.BasePath=Path.Combine(Path.GetDirectoryName(logPath),Path.GetFileNameWithoutExtension(logPath));s.Vram=vram.Checked;s.Nvidia=nvidia.Checked;
   if(s.CPU&&affinity.SelectedIndex>0){
    var selected=new List<CoreMap>();CoreMap single=affinity.SelectedItem as CoreMap;
    if(single!=null)selected.Add(single);else{int lo=256,hi=-1;foreach(var c in coreChoices){lo=Math.Min(lo,c.Efficiency);hi=Math.Max(hi,c.Efficiency);}if(lo==hi)throw new Exception(T("No distinct heterogeneous CPU efficiency classes","서로 다른 CPU 효율 클래스를 찾을 수 없습니다."));int wanted=affinity.SelectedIndex==1?hi:lo;foreach(var c in coreChoices)if(c.Efficiency==wanted)selected.Add(c);}
    if(selected.Count==0)throw new Exception(T("No selected CPU affinity targets","선택한 CPU 대상이 없습니다."));s.Affinity=selected.ToArray();s.Workers=Math.Min(s.Workers,selected.Count);
   }
   if(s.Capture)s.Frames=new FrameCapture{Pid=(int)gamePid.Value,Exe=pm,BasePath=s.BasePath};
   if(s.Guard){sensorLog=new StreamWriter(s.BasePath+"-sensors.csv",false,new System.Text.UTF8Encoding(true));sensorLog.WriteLine("timestamp,qpc_ticks,id,name,type,value");}
   Toggle(false);reportKo.Enabled=reportEn.Enabled=false;lastReportBase=null;progress.Value=0;SetStatus("Running...");File.WriteAllText(Path.ChangeExtension(logPath,".txt"),"Start: "+DateTime.Now.ToString("o")+"\r\nCPU workers: "+(s.CPU?s.Workers:0)+"\r\nRAM MiB: "+(s.RAM?s.RamMiB:0)+"\r\nGPU blend layers: "+(s.GPU?s.Layers:0)+"\r\nProtected GPU target: "+(s.GpuTarget==null?"N/A":s.GpuTarget.Label)+"\r\nDisk: "+(s.Disk?s.DiskFolder:"OFF")+"\r\nVRAM readback: "+s.Vram+"\r\nCPU affinity: "+AffinityRaw()+"\r\nNVIDIA telemetry: "+s.Nvidia+"\r\nDuration sec: "+s.Seconds+"\r\nPulse: "+s.Pulse+"\r\nLogical processors: "+Environment.ProcessorCount+"\r\nOS: "+Environment.OSVersion+"\r\nSensor mode: "+(s.SensorMode?"Installed CPU sensor (PawnIO)":"Portable")+"\r\nThermal guard: "+s.Guard+"; CPU limit: "+s.CpuLimit+"; GPU limit: "+s.GpuLimit+"\r\nCapture PID: "+(s.Capture&&s.Frames!=null?s.Frames.Pid:0)+"\r\n");s.Start();timer.Start();
  }catch(Exception e){if(s!=null){s.Fail("Startup",e);timer.Start();}else if(log!=null){log.Dispose();log=null;}MessageBox.Show(e.Message,T("Unable to start","시작할 수 없음"));}
 }
 static string F(double d){if(Double.IsNaN(d)||Double.IsInfinity(d))return "";return d.ToString("0.00",CultureInfo.InvariantCulture);}
 static double Ms(long ticks){return ticks*1000.0/Stopwatch.Frequency;}
 void Tick(){
  if(s==null)return;
  if(s.Clock.Elapsed.TotalSeconds>=s.Seconds){if(!s.Stop&&(s.HasLoad||s.SensorMode)&&s.Guard&&!s.ThermalReady)s.Fail("Thermal safety",new Exception("Session ended before required sensors were verified; no workload armed"));else s.Stop=true;}
  if(reportWorker==null)try{Sample();}catch(Exception e){s.Fail("Telemetry",e);}
  bool live=false;foreach(Thread t in s.Threads)if(t.IsAlive)live=true;
  if(s.Stop&&!live){
   if(!String.IsNullOrEmpty(s.BasePath)&&reportWorker==null){
    try{if(log!=null)log.Dispose();if(sensorLog!=null)sensorLog.Dispose();}catch(Exception e){s.Fail("Log close",e);}log=null;sensorLog=null;
    Session finished=s;recordedElapsed=finished.Clock.Elapsed.TotalSeconds;finalCompleted=!finished.UserStopRequested&&recordedElapsed>=finished.Seconds;
    bool complete=finalCompleted;double elapsed=recordedElapsed;
    analysisStatus="Generating bilingual reports";reportWorker=new Thread(delegate(){
     FrameAnalysis facts=null;string issue="";
     if(finished.Capture)try{facts=IncidentReport.Write(finished.BasePath,Stopwatch.Frequency,!finished.HasLoad);}catch(Exception ex){issue=" | Incident analysis error: "+ex.Message;}
     try{CustomerReport.Write(finished,facts,complete,elapsed);analysisStatus="Customer reports saved"+issue;}catch(Exception ex){analysisStatus="Customer report error: "+ex.Message+issue;}
    });reportWorker.IsBackground=true;reportWorker.Start();SetStatus(analysisStatus);return;
   }
   if(reportWorker!=null&&reportWorker.IsAlive){SetStatus(analysisStatus);return;}
   timer.Stop();string outcome=s.Failed?"FAILED — "+s.Error:(reportWorker!=null?finalCompleted:!s.UserStopRequested&&s.Clock.Elapsed.TotalSeconds>=s.Seconds)?"Completed":"Stopped by user";
   if(reportWorker!=null&&analysisStatus.StartsWith("Customer reports saved",StringComparison.Ordinal)){lastReportBase=s.BasePath;reportKo.Enabled=reportEn.Enabled=true;}
   if(s.Failed&&s.Error.StartsWith("Thermal safety")){System.Media.SystemSounds.Hand.Play();if(s.Capture)outcome+=" | Stop game manually.";}
   SetStatus(outcome);try{if(log!=null)log.Dispose();if(sensorLog!=null)sensorLog.Dispose();File.AppendAllText(Path.ChangeExtension(logPath,".txt"),"End: "+DateTime.Now.ToString("o")+"\r\nResult: "+outcome+"\r\nFrame capture: "+(s.Capture&&s.Frames!=null?s.Frames.Status:"OFF")+"\r\nCounters: "+s.DiagnosticStatus+"\r\nMetadata: "+s.MetadataStatus+"\r\nWHEA: "+s.WheaStatus+"\r\nAnalysis: "+(analysisStatus??"OFF")+"\r\n");SetStatus(statusEnglish+" | CSV saved. "+(analysisStatus??""));}catch(Exception e){SetStatus(statusEnglish+" | Log error: "+e.Message);}log=null;sensorLog=null;s=null;reportWorker=null;analysisStatus=null;Toggle(true);if(closing)Close();
  }
 }
 void Sample(){
  double now=s.Clock.Elapsed.TotalSeconds,dt=Math.Max(.001,now-prevElapsed);long[] c=Native.Cpu();long total=(c[1]-prevCpu[1])+(c[2]-prevCpu[2]);double cp=total>0?100.0*(total-(c[0]-prevCpu[0]))/total:0;prevCpu=c;
  double avail=Native.Memory().available/1048576.0;long db=Interlocked.Read(ref s.DiskBytes),dn=Interlocked.Read(ref s.DiskOps),dtime=Interlocked.Read(ref s.DiskTicks),gf=Interlocked.Read(ref s.GpuFrames),gt=Interlocked.Read(ref s.GpuTicks);
  double diskRate=(db-prevDiskBytes)/1048576.0/dt,dAvg=dn>prevDiskOps?Ms(dtime-prevDiskTicks)/(dn-prevDiskOps):0,gFps=(gf-prevGpuFrames)/dt,gAvg=gf>prevGpuFrames?Ms(gt-prevGpuTicks)/(gf-prevGpuFrames):0;
  double dMax=Ms(Interlocked.Read(ref s.DiskMax)),gMax=Ms(Interlocked.Read(ref s.GpuMax));
  ThermalReading tr=s.Temperature;double ct=tr==null?Double.NaN:tr.CPU,gtp=tr==null?Double.NaN:tr.GPU;long qpc=Stopwatch.GetTimestamp();double age=tr==null?Double.NaN:Ms(qpc-tr.Stamp);if(age>5000){ct=Double.NaN;gtp=Double.NaN;}
  if(sensorLog!=null&&tr!=null&&tr.Stamp!=lastSensorStamp){foreach(var sensor in tr.Sensors)sensorLog.WriteLine(tr.Time.ToString("o")+","+tr.Stamp+","+LogText.Q(sensor.Id)+","+LogText.Q(sensor.Name)+","+LogText.Q(sensor.Type)+","+F(sensor.Value));sensorLog.Flush();lastSensorStamp=tr.Stamp;}
  PerfSample perf=s.Performance;double pAge=perf==null?Double.NaN:Ms(qpc-perf.Stamp);
  bool fresh=perf!=null&&pAge<10000;
  string coreMax=fresh?F(perf.HighCpu):"",fastMax=fresh?F(perf.FastCpu):"",slowMax=fresh?F(perf.SlowCpu):"",gpuBusy=fresh?F(perf.GpuBusy):"",gameGpu=fresh?F(perf.GameGpuBusy):"";
  ExtraSample ext=s.Extra;double ioAge=ext==null?Double.NaN:Ms(qpc-ext.Stamp);bool ioFresh=ext!=null&&ioAge<10000;
  string dr=ioFresh?F(ext.Read):"",dw=ioFresh?F(ext.Write):"",da=ioFresh?F(ext.Active):"",pr=ioFresh?F(ext.PageReads):"";
  FrameWindow fw=s.Capture&&s.Frames!=null?s.Frames.Snapshot():new FrameWindow();
  string fs=s.Capture&&s.Frames!=null?s.Frames.Status:"OFF";
  string phase=s.Stop?"STOP":!s.HasLoad?"PASSIVE":s.Guard&&!s.ThermalReady?"SENSOR_CHECK":s.High?"HIGH":"LOW";string state=s.Failed?"ERROR":s.Stop?"STOPPING":"RUN";
  if(log!=null)log.WriteLine(String.Join(",",new string[]{DateTime.Now.ToString("o"),F(now),phase,s.CPU?"1":"0",s.RAM?"1":"0",s.GPU?"1":"0",s.Disk?"1":"0",s.Vram?"1":"0",F(cp),F(avail),s.RamAllocated.ToString(),Interlocked.Read(ref s.RamPasses).ToString(),Interlocked.Read(ref s.RamErrors).ToString(),Interlocked.Read(ref s.CpuRounds).ToString(),F(diskRate),F(dAvg),F(dMax),F(gFps),F(gAvg),F(gMax),F(dt*1000),state,qpc.ToString(),Stopwatch.Frequency.ToString(),F(ct),F(gtp),F(age),s.Guard?"1":"0",(s.Capture&&s.Frames!=null)?s.Frames.Pid.ToString():"",fw.Chain,fw.Count.ToString(),F(fw.Fps),F(fw.P95),F(fw.P99),F(fw.Max),fw.Slow33.ToString(),fw.Slow50.ToString(),"\""+fs.Replace("\"","\"\"")+"\"",coreMax,fastMax,slowMax,gpuBusy,gameGpu,F(pAge),LogText.Q(s.DiagnosticStatus),LogText.Q(s.ThermalStatus),s.WheaStatus.StartsWith("OK")?s.WheaHistoryCount.ToString():"",s.WheaStatus.StartsWith("OK")?s.WheaSessionCount.ToString():"",LogText.Q(s.WheaStatus),dr,dw,da,pr,F(ioAge),LogText.Q(s.IOStatus),LogText.Q(s.NvidiaStatus),Interlocked.Read(ref s.VramPasses).ToString(),Interlocked.Read(ref s.VramErrors).ToString(),fresh?F(perf.FastFreqMin):"",fresh?F(perf.FastFreqMax):"",fresh?F(perf.SlowFreqMin):"",fresh?F(perf.SlowFreqMax):"",fresh?F(perf.FastPerfMin):"",fresh?F(perf.FastPerfMax):"",fresh?F(perf.SlowPerfMin):"",fresh?F(perf.SlowPerfMax):"",fresh?F(perf.DpcMax):"",fresh?F(perf.InterruptMax):"",fresh?F(perf.FastActiveFreqMin):"",fresh?F(perf.FastActiveFreqMax):"",fresh?F(perf.SlowActiveFreqMin):"",fresh?F(perf.SlowActiveFreqMax):"",fresh?F(perf.FastActivePerfMin):"",fresh?F(perf.FastActivePerfMax):"",fresh?F(perf.SlowActivePerfMin):"",fresh?F(perf.SlowActivePerfMax):"",fresh&&perf.HasClasses?perf.FastActiveCount.ToString():"",fresh&&perf.HasClasses?perf.SlowActiveCount.ToString():""}));
  prevElapsed=now;prevDiskBytes=db;prevDiskOps=dn;prevDiskTicks=dtime;prevGpuFrames=gf;prevGpuTicks=gt;
  progress.Value=Math.Min(100,(int)(100*now/s.Seconds));SetStatus(state+" | "+phase+" | "+F(now)+" / "+s.Seconds+" s"+(s.Failed?" | "+s.Error:""));
  SetReport((s.GpuTarget==null?"":"Matched GPU           "+s.GpuTarget.Description+"\r\n")+"CPU busy             "+F(cp)+" %\r\nAvailable RAM        "+F(avail)+" MiB\r\nRAM allocated        "+s.RamAllocated+" MiB | passes "+Interlocked.Read(ref s.RamPasses)+" | errors "+Interlocked.Read(ref s.RamErrors)+"\r\nDisk throughput      "+F(diskRate)+" MiB/s | avg "+F(dAvg)+" ms | max "+F(dMax)+" ms\r\nGPU submit FPS       "+F(gFps)+" | avg "+F(gAvg)+" ms | max "+F(gMax)+" ms\r\nSample interval      "+F(dt*1000)+" ms\r\nTemperature          CPU "+(F(ct)==""?"N/A":F(ct)+" C")+" | GPU "+(F(gtp)==""?"N/A":F(gtp)+" C")+" | age "+F(age)+" ms\r\nThermal guard        "+(s.Guard?(s.HasLoad?(s.Stop?"STOPPED":s.ThermalReady?"ARMED":"CHECKING"):"WARNING ONLY"):"OFF")+" | limits "+s.CpuLimit+"/"+s.GpuLimit+" C\r\nSensor status        "+s.ThermalStatus+"\r\nCPU max thread      "+coreMax+" % | fast class "+fastMax+" | efficient class "+slowMax+"\r\nGPU busiest engine   "+gpuBusy+" % | game "+gameGpu+" %\r\nWindows counters     "+s.DiagnosticStatus+" | age "+F(pAge)+" ms\r\nWHEA                  "+s.WheaStatus+" | new "+(s.WheaStatus.StartsWith("OK")?s.WheaSessionCount.ToString():"N/A")+"\r\nDisk read/write      "+dr+" / "+dw+" ms | active "+da+" %\r\nHard page reads/sec  "+pr+" | "+s.IOStatus+"\r\nNVIDIA telemetry    "+s.NvidiaStatus+"\r\nVRAM passes/errors   "+Interlocked.Read(ref s.VramPasses)+"/"+Interlocked.Read(ref s.VramErrors)+"\r\nGame capture         "+fs+"\r\nGame present FPS     "+F(fw.Fps)+" | P95 "+F(fw.P95)+" ms | P99 "+F(fw.P99)+" ms\r\nGame present gaps    max "+F(fw.Max)+" ms | >=33.3 ms "+fw.Slow33+" | >=50 ms "+fw.Slow50+"\r\nLog                  "+Path.GetFileName(logPath));
  if(s.RAM&&!s.Stop&&avail<1024)s.Fail("Safety",new Exception("Available RAM below 1 GiB"));
 }
}
}
