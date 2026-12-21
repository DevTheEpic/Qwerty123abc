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
  var setFormat=typeof(PlayerSettings).GetMethod("SetDefaultTextureCompressionFormat",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
  if(setFormat==null)throw new MissingMethodException("No Android texture format setting found");
  var formatType=setFormat.GetParameters()[1].ParameterType;
  object astc=formatType.IsEnum?Enum.ToObject(formatType,3):Convert.ChangeType(3,formatType);
  setFormat.Invoke(null,new object[]{BuildTargetGroup.Android,astc});
  EditorUserBuildSettings.androidBuildSubtarget=MobileTextureSubtarget.ASTC;
  if(!File.Exists("Assets/TextMesh Pro/Shaders/SDFFunctions.hlsl")){
   var tmp=UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.textmeshpro/package.json");
   if(tmp!=null){
    var essentials=Path.Combine(tmp.resolvedPath,"Package Resources","TMP Essential Resources.unitypackage");
    if(File.Exists(essentials))AssetDatabase.ImportPackage(essentials,false);
    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
   }
  }
  if(!MarrowProjectValidation.ValidateProject()){
   var issues=new List<MarrowProjectValidation.MarrowValidationRule>();
   MarrowProjectValidation.GetIssues(issues);
   MarrowProjectValidation.FixIssues(issues);
   AssetDatabase.SaveAssets();
   AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
   if(!MarrowProjectValidation.ValidateProject()){
    issues.Clear();
    MarrowProjectValidation.GetIssues(issues);
    throw new InvalidOperationException("Project validation failed: "+string.Join(", ",issues.ConvertAll(x=>x.message)));
   }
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
  var packed=StagePallet.Export(folder,"BuildArtifacts",pallet.Barcode.ID);
  Debug.Log("Kestrel Android pallet exported: "+packed);
  if(Application.isBatchMode){
   Directory.CreateDirectory("Assets/StreamingAssets");
   File.Copy(packed,"Assets/StreamingAssets/Kestrel-Android-Pallet.zip",true);
   AssetDatabase.Refresh();
   var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
   if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,"Assets/Kestrel/Export.unity"))throw new IOException("Scene save failed");
   EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Kestrel/Export.unity",true)};
  }
 }
}
