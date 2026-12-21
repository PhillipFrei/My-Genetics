using System;
namespace MHGenetics;

// Runtime-only evidence. No additional serialized classes, IDs or data.
public sealed record SaveStamp(string Path,long Length,long LastWriteUtcTicks,string Sha256);
public sealed class UninstallFlow {
 public sealed class Attempt {
  internal Attempt(object game,string path){Game=game;Path=path;}
  internal object Game {get;}
  public string Path {get;}
  internal bool HistoryOmitted;
 }
 object game;
 Attempt active;
 public SaveStamp Candidate {get;private set;}
 public bool ArmedFor(object current)=>current!=null&&ReferenceEquals(current,game);
 public void Reset(){game=null;active=null;Candidate=null;}
 public void Arm(object current){Reset();game=current??throw new ArgumentNullException(nameof(current));}
 // Only a new, non-autosave file of the armed game can be evidence.
 public Attempt Begin(object current,string path,bool alreadyExists,bool prepared,bool manual){
  if(!ArmedFor(current)||active!=null||!prepared||!manual||string.IsNullOrEmpty(path))return null;
  if(alreadyExists){if(Candidate?.Path==path)Candidate=null;return null;}
  Candidate=null;return active=new Attempt(current,path);
 }
 public void MarkOmitted(object current){
  if(active!=null&&ReferenceEquals(current,active.Game))active.HistoryOmitted=true;
 }
 public bool CanFinish(Attempt attempt)=>attempt!=null&&ReferenceEquals(attempt,active)&&ArmedFor(attempt.Game)&&attempt.HistoryOmitted;
 public void Finish(Attempt attempt,SaveStamp stamp,bool succeeded){
  if(attempt==null||!ReferenceEquals(attempt,active))return;
  if(succeeded&&CanFinish(attempt)&&stamp!=null&&stamp.Path==attempt.Path&&stamp.Length>0&&!string.IsNullOrEmpty(stamp.Sha256))
   Candidate=stamp;
  active=null;
 }
 public bool Matches(object current,SaveStamp checkedFile)=>ArmedFor(current)&&Candidate!=null&&Candidate==checkedFile;
}
