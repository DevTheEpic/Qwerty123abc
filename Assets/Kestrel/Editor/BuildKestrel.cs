using SLZ.Marrow;
using SLZ.Marrow.Interaction;
using UnityEditor;
using UnityEngine;
using System.IO;
using System.Collections.Generic;

public static class BuildKestrel {
 const string Dir="Assets/Kestrel/";
 static Transform Node(Transform parent,string name,Vector3 position){
  var t=new GameObject(name).transform;
  t.SetParent(parent,false);t.localPosition=position;return t;
 }
 static Vector3 V(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
 static void Box(Transform t,Vector3 p,Vector3 size){
  var c=t.gameObject.AddComponent<BoxCollider>();c.center=p;c.size=size;
 }
 [MenuItem("Tools/Kestrel/Create airframe")]
 public static void Build(){
  var shader=AssetDatabase.LoadAssetAtPath<Shader>("Packages/com.unity.render-pipelines.universal/Shaders/LitMAS/LitMAS.shader");
  if(!shader)throw new System.Exception("SLZ LitMAS is required for Quest");
  var root=Node(null,"KestrelKT07",Vector3.zero);
  var body=root.gameObject.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;body.interpolation=RigidbodyInterpolation.Interpolate;
  var materials=new Dictionary<Vector3,Material>();
  using(var r=new BinaryReader(File.OpenRead(Dir+"Editor/Model.bytes"))){
   int count=r.ReadInt32();
   for(int i=0;i<count;i++){
    string name=r.ReadString();var part=Node(root,name,V(r));
    int n=r.ReadInt32();var vertices=new Vector3[3*n];var normals=new Vector3[3*n];var uv=new Vector2[3*n];
    var byColor=new Dictionary<Vector3,List<int>>();
    for(int j=0;j<n;j++){
     var rgb=V(r);
     if(!byColor.ContainsKey(rgb))byColor.Add(rgb,new List<int>());
     for(int k=0;k<3;k++){int a=j*3+k;vertices[a]=V(r);normals[a]=V(r);uv[a]=new Vector2(r.ReadSingle(),r.ReadSingle());byColor[rgb].Add(a);}
    }
    var mesh=new Mesh{name=name,indexFormat=vertices.Length>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16,vertices=vertices,normals=normals,uv=uv,subMeshCount=byColor.Count};
    var palette=new List<Material>();
    foreach(var pair in byColor){
     var c=pair.Key;
     if(!materials.ContainsKey(c)){
      var m=new Material(shader);
      var id=Mathf.RoundToInt(c.x*100);
      string texture=id==56?"Skin":id==62?"Lining":id==63?"Deck":id==64?"Hatch":id==65?"Ramp":"Panel";
      var albedo=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+texture+".png");
      if(!albedo)throw new IOException("Missing "+texture+".png");
      if(m.HasProperty("_BaseMap"))m.SetTexture("_BaseMap",albedo);
      else if(m.HasProperty("_MainTex"))m.SetTexture("_MainTex",albedo);
      else throw new IOException("Missing LitMAS texture slot");
      if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",Color.white);
      if(m.HasProperty("_Color"))m.SetColor("_Color",Color.white);
      Debug.Log("Kestrel material "+shader.name+" "+albedo.name);
      if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.14f);
      if(id==66){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",Color.black);}
      if(m.HasProperty("_Cull"))m.SetFloat("_Cull",0);
      AssetDatabase.CreateAsset(m,Dir+"Paint"+materials.Count+".mat");materials.Add(c,m);
     }
     mesh.SetTriangles(pair.Value,palette.Count);
     if(name=="Windshield"){
      var pane=new Material(materials[c]);
      if(pane.HasProperty("_Cull"))pane.SetFloat("_Cull",2);
      AssetDatabase.CreateAsset(pane,Dir+"ExteriorGlass.mat");palette.Add(pane);
     }else palette.Add(materials[c]);
    }
    mesh.RecalculateBounds();mesh.RecalculateTangents();
    AssetDatabase.CreateAsset(mesh,Dir+name+".asset");
    part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
    part.gameObject.AddComponent<MeshRenderer>().sharedMaterials=palette.ToArray();
    if(name=="PortDoor"||name=="StarboardDoor")Box(part,Vector3.zero,new Vector3(.15f,2.18f,1.34f));
    if(name=="CockpitDoor")Box(part,Vector3.zero,new Vector3(1.12f,2.18f,.09f));
    if(name=="Ramp"){
     Box(part,new Vector3(0,-.05f,-1.44f),new Vector3(3.6f,.12f,2.88f));
     part.localRotation=Quaternion.Euler(-19,0,0);
    }
   }
  }
  Box(root,new Vector3(0,.91f,-.5f),new Vector3(4,.26f,9.8f));
  Box(root,new Vector3(0,4.05f,-.5f),new Vector3(4,.36f,9.8f));
  Box(root,new Vector3(0,2.2f,4.35f),new Vector3(4,2.4f,.15f));
  foreach(int sign in new[]{-1,1}){
   Box(root,new Vector3(sign*2.06f,2.2f,-2.21f),new Vector3(.16f,2.5f,6.38f));
   Box(root,new Vector3(sign*2.06f,2.2f,3.36f),new Vector3(.16f,2.5f,2.08f));
   Box(root,new Vector3(sign*1.35f,2.14f,2.61f),new Vector3(1.55f,2.2f,.14f));
   Box(root,new Vector3(sign*6.1f,3.83f,.14f),new Vector3(8,.22f,2));
  }
  for(int i=0;i<10;i++){
   int sign=i%2==0?-1:1;
   var p=i<2?new Vector3(sign*.61f,1.58f,3.42f):new Vector3(sign*1.54f,1.51f,-4.42f+((i-2)/2)*1.52f);
   var mount=Node(root,"Station"+i,p);mount.localRotation=Quaternion.Euler(0,i<2?0:-90*sign,0);
   var seat=mount.gameObject.AddComponent<Seat>();
   seat.seatRb=body;
   seat.frontIngress=true;seat.leftIngress=true;seat.rightIngress=true;
   seat.footLf=Node(mount,"LeftFoot",new Vector3(-.14f,-.43f,.42f));
   seat.footRt=Node(mount,"RightFoot",new Vector3(.14f,-.43f,.42f));
   seat.minSeatBounds=new Vector3(-.16f,-.05f,-.1f);
   seat.maxSeatBounds=new Vector3(.16f,.2f,.19f);
   seat.spineRom=new Vector4(45,60,30,15);
   var so=new SerializedObject(seat);
   foreach(string axis in new[]{"primaryUpDown","primaryLeftRight","secondaryUpDown","secondaryLeftRight"})
    so.FindProperty(axis).enumValueIndex=4;
   so.ApplyModifiedPropertiesWithoutUndo();
   var trigger=mount.gameObject.AddComponent<BoxCollider>();
   trigger.isTrigger=true;trigger.center=new Vector3(0,.12f,.13f);trigger.size=new Vector3(.58f,.6f,.54f);
  }
  for(int i=10;i<18;i++){
   var p=new[]{new Vector3(-10,4,0),new Vector3(0,7, -8),new Vector3(0,1,6),new Vector3(0,3.59f,-1.37f),new Vector3(0,3.59f,-1.37f),new Vector3(0,2.6f,3.7f),new Vector3(0,3,-3),new Vector3(0,3,-3.4f)}[i-10];
   var lamp=Node(root,"Lamp"+i,p).gameObject.AddComponent<Light>();
   lamp.color=i==10||i==11||i==14?Color.red:i==17?Color.green:i==16?Color.yellow:Color.white;
   lamp.range=i==12?22:i==15?1.5f:4;lamp.intensity=1.5f;lamp.shadows=LightShadows.None;lamp.enabled=false;
   if(i==13||i==14){lamp.range=6.2f;lamp.intensity=2.3f;lamp.type=LightType.Spot;lamp.spotAngle=132;lamp.transform.localRotation=Quaternion.Euler(90,0,0);}
   if(i==12)lamp.type=LightType.Spot;
  }
  Box(root,new Vector3(0,3.32f,2.61f),new Vector3(1.16f,.2f,.14f));
  var taxi=Node(root,"Taxi",new Vector3(0, .88f,6.95f)).gameObject.AddComponent<Light>();
  taxi.type=LightType.Spot;taxi.range=13;taxi.spotAngle=65;taxi.intensity=2;taxi.enabled=false;
  taxi.transform.localRotation=Quaternion.Euler(10,0,0);
  var entity=root.gameObject.AddComponent<MarrowEntity>();
  var mb=root.gameObject.AddComponent<MarrowBody>();
  var bodyData=new SerializedObject(mb);
  var parentField=bodyData.FindProperty("<Entity>k__BackingField");
  if(parentField!=null){
   parentField.objectReferenceValue=entity;
   bodyData.ApplyModifiedPropertiesWithoutUndo();
  }
  PrefabUtility.SaveAsPrefabAsset(root.gameObject,Dir+"KestrelKT07.prefab",out bool saved);
  Object.DestroyImmediate(root.gameObject);
  if(!saved)throw new IOException("Prefab save failed");
  AssetDatabase.SaveAssets();
 }
}
