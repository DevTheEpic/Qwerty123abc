using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

public static class StagePallet {
 public static string Export(string folder,string output,string barcode){
  var input=new DirectoryInfo(folder);
  if(string.IsNullOrWhiteSpace(barcode)||barcode!=input.Name||barcode==".."||barcode==".")throw new InvalidDataException("Unexpected pallet folder");
  var files=input.GetFiles("*",SearchOption.AllDirectories);
  var metadata=input.GetFiles("*pallet.json").Single();
  if(!File.ReadAllText(metadata.FullName).Contains(barcode))throw new InvalidDataException("Pallet barcode missing");
  string[] excluded={".dll",".cs",".exe",".zip",".py",".fbx",".blend",".csproj"};
  if(files.Any(f=>excluded.Contains(f.Extension.ToLowerInvariant())))throw new InvalidDataException("Unexpected source or binary");
  if(!files.Any(f=>{
   using(var stream=f.OpenRead()){
    var bytes=new byte[8];
    return stream.Read(bytes,0,8)==8&&Encoding.ASCII.GetString(bytes)=="UnityFS\0";
   }
  }))throw new InvalidDataException("No Unity bundle");
  Directory.CreateDirectory(output);
  var destination=Path.Combine(output,"Kestrel-Android-Pallet.zip");
  var temp=destination+"."+Guid.NewGuid()+".tmp";
  try{
   using(var zip=ZipFile.Open(temp,ZipArchiveMode.Create)){
    foreach(var file in files)zip.CreateEntryFromFile(file.FullName,barcode+"/"+file.FullName.Substring(input.FullName.TrimEnd('/','\\').Length+1).Replace('\\','/'));
   }
   if(File.Exists(destination))File.Delete(destination);
   File.Move(temp,destination);
   return destination;
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
}
