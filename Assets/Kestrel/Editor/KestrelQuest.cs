using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using SLZ.Marrow;
using SLZ.Marrow.Warehouse;
using SLZ.MarrowEditor;

public static class KestrelQuest {
 [MenuItem("Tools/Kestrel/Pack Android pallet")]
 public static void Pack(){
  if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)throw new InvalidOperationException("Android build target required");
  if(!MarrowProjectValidation.ValidateProject()){
   var issues=new List<MarrowProjectValidation.MarrowValidationRule>();
   MarrowProjectValidation.GetIssues(issues);
   MarrowProjectValidation.FixIssues(issues);
   if(!MarrowProjectValidation.ValidateProject())throw new InvalidOperationException("Project validation failed");
  }
  BuildKestrel.Build();
  const string path="Assets/Kestrel/KestrelKT07.prefab";
  var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
  var seats=prefab.GetComponentsInChildren<Seat>(true);
  if(seats.Length!=10)throw new InvalidOperationException("Missing seats");
  foreach(var seat in seats)if(!seat.seatRb||!seat.footLf||!seat.footRt)throw new InvalidOperationException("Incomplete seat");
  var pallet=Pallet.CreatePallet("Kestrel","Bustus");
  var dir=MarrowSDK.GetMarrowAssetsPath("_Pallets",pallet.Barcode.ID).Replace('\\','/');
  Directory.CreateDirectory(dir);
  AssetDatabase.Refresh();
  string file=dir+"/"+pallet.GetAssetFilename();
  if(File.Exists(file))pallet=AssetDatabase.LoadAssetAtPath<Pallet>(file);
  else AssetDatabase.CreateAsset(pallet,file);
  if(pallet.Crates.Count==0){
   var crate=Crate.CreateCrate(typeof(SpawnableCrate),pallet,"Kestrel KT07",new MarrowAsset(AssetDatabase.AssetPathToGUID(path)));
   AssetDatabase.CreateAsset(crate,dir+"/"+crate.GetAssetFilename());
   pallet.Crates.Add(crate);
   EditorUtility.SetDirty(pallet);
  }
  AssetDatabase.SaveAssets();
  AssetDatabase.Refresh();
  if(!PalletPackerEditor.PackPallet(pallet,out var result)||result==null||!string.IsNullOrEmpty(result.Error))
   throw new InvalidOperationException("Marrow pack failed: "+result?.Error);
  var folder=AddressablesManager.EvaluateProfileValueBuildPathForPallet(pallet,AddressablesManager.ProfilePalletID);
  var output=Environment.GetEnvironmentVariable("OUTPUT_DIRECTORY");
  if(string.IsNullOrWhiteSpace(output))output="BuildArtifacts";
  Debug.Log(StagePallet.Export(folder,output,pallet.Barcode.ID));
 }
}
