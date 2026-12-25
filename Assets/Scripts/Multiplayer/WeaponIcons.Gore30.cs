using System;
using F = Ratms.Networking.IconForge;
using M = Ratms.Networking.ForgeMat;
using C32 = UnityEngine.Color32;

namespace Ratms.Networking
{
/// <summary>
///  0.99.30 — LA SEGUNDA RONDA: los otros 24 «sí» (página 11), con el estilo usado y con sangre.
///  Mismas normas que en WeaponIcons.Gore29: lienzo de 84 y, entre Extra() y Extra(false), lo que solo sale en el icono.
/// </summary>
public static partial class WeaponIcons
{
 // ---- armas de fuego ----
 public static F GMortar(F f){ 
  f.At(0,0); f.Bar(8,2,24,-28,1.7f,IronB,1.5f).Bar(6,2,8,-29,1.7f,IronB,1.5f).Bar(12,-14,20,-14,0.9f,Rust).Poly(IronB,2,-34,-30,-6,-30,-9,-25,-31,-25); 
  f.At(-6,-2,58); f.Lathe(-26,34,0,x=>x<-22?5.6f:x>30?7.8f:6.6f,OliveW).Lathe(-31,-25,0,x=>4.2f+(x+31)*0.25f,IronB).Box(-6,0,3.4f,15,Rust,0.6f,1.2f).Box(14,0,2.6f,14.6f,HazW,0.4f,1).Ell(34,0,2.2f,7,Dark,1,false).Box(2,0,7,14.4f,Tape,0.6f,1);
  f.At(); f.Weather(21,1.2f,1.1f,1.1f); f.At(-6,-2,58).Stencil("ARRIBA",22,0,4,InkW,0.9f,0.15f,0.25f); for(int i=0;i<5;i++) f.Stencil("I",-19+i*2,0.6f,4,InkW,0.85f,0.13f); return f.Blooded(31,-2,3.8f,4,0.95f).Blooded(-12,4,2.4f,9,0.8f); }
 public static F GSniper(F f){ f.At(0,-1,34);
  f.Poly(WoodW,2.6f,-6,3,-14,2,-22,-1,-37,-2,-37,-11,-28,-9.4f,-20,-7,-15,-10,-12,-9.6f,-9,-3.4f,-4,-3); f.Lathe(-6,30,0.6f,x=>1.9f-(x+6)*0.012f,Iron30).Lathe(28,37,0.6f,x=>2.7f,IronB).Box(-1,-0.6f,15,5.4f,IronB,1,1.6f).Poly(WoodW,1.6f,6,-1.4f,20,-1.4f,19,-4,7,-4.6f).Ring(-3,-4.8f,3,1,IronB,170,370).Bar(-2,-3,-3,-6,0.5f,Steel,0.4f).Bar(-5,1,-8,-3,0.8f,Steel,1.2f);
  f.Bar(-7,4,-7,7,0.9f,IronB).Bar(5,3,5,7,0.9f,IronB).Lathe(-14,13,8.6f,x=>x<-10||x>8?3.1f:2.2f,IronB).Ell(13,8.6f,1,2.7f,GlowR,0.6f,false); f.Bar(18,-3,13,-15,0.9f,IronB,0.8f).Bar(18,-3,24,-14,0.9f,IronB,0.8f); for(int i=0;i<4;i++) f.Bar(-32+i*1.7f,-2.6f,-31+i*1.7f,-10,0.7f,Cloth,0.7f);
  f.At(); f.Weather(22,1.2f,0.9f,1); f.At(0,-1,34); for(int i=0;i<8;i++) f.Stencil("I",-23+i*1.4f,-4.6f+i*0.25f,2.8f,InkW,0.9f,0.14f); f.Stencil("QUIETA",0,-1,2.4f,InkW,0.85f,0.15f,0.2f); return f.Blooded(33,1,2.8f,5,0.9f).Blooded(-30,-6,3,8,0.85f); }
 public static F GPistol(F f){ f.At(0,2,12);
  f.Poly(IronB,2.4f,-22,1,-10,1,-13,-26,-28,-23); f.Poly(WoodD,1.8f,-20,-2,-13,-2,-15.6f,-22,-25,-20); f.Box(4,7,54,11,Iron30,1.4f,2.4f).Box(2,-0.4f,42,5,IronB,1,1.4f).Ring(-4,-6.4f,6,1.5f,IronB,170,380).Bar(-3,-3,-4.6f,-9,0.8f,Steel,0.6f).Ell(31,7.6f,1.2f,2.4f,Dark,0.6f,false).Box(-20,14,4,2.4f,IronB,0.4f,0.8f).Box(26,13.8f,2.6f,2.4f,IronB,0.4f,0.8f).Bar(-23,11,-28,15,1.4f,IronB,1);
  for(int i=0;i<6;i++) f.Bar(-18+i*2,3,-18+i*2,11,0.5f,Dark,0.5f,false); f.Box(6,10.4f,10,2.6f,Dark,0.4f,0.8f,false);
  f.At(); f.Weather(23,1.2f,1,1.2f); f.At(0,2,12).Stencil("CALLA",15,5.4f,4,InkW,0.9f,0.15f,0.25f); SkullR(f,-19,-11,0.62f,-6); f.At(0,2,12); return f.Blooded(28,8,4,4,0.95f).Blooded(-6,2,2.4f,8,0.8f).Blooded(-22,-20,2.6f,11,0.8f); }
 public static F GBow(F f){ f.At(0,0,38);
  f.Ring(-9,0,27,2.1f,WoodW,-68,68).Ring(-9,0,27,2.8f,Cloth,-11,11); for(int i=0;i<3;i++){ f.Ring(-9,0,27.6f,2.5f,Tape,34+i*9,37+i*9); f.Ring(-9,0,27.6f,2.5f,Tape,-37-i*9,-34-i*9);} 
  f.Bar(1.2f,25,-20,0,0.42f,Rope,0.42f).Bar(1.2f,-25,-20,0,0.42f,Rope,0.42f); f.Bar(-24,0,28,0,1.1f,OldBone,1).Poly(Rust,1.2f,27,4.4f,38,0,27,-4.4f,29.4f,0).Poly(ClothD,0.8f,-24,0.4f,-30,4.6f,-22,4.6f,-16,0.4f).Poly(ClothD,0.8f,-24,-0.4f,-30,-4.6f,-22,-4.6f,-16,-0.4f);
  f.Bar(18,-5,21,-14,0.5f,Rope,0.5f).Bar(17,5,20,13,0.5f,Rope,0.5f); f.Ell(21.4f,-16,1.9f,2.2f,OldBone,1.2f); 
  f.At(); f.Weather(24,1.3f,1.2f,0.8f); return f.At(0,0,38).Blooded(33,0,3.6f,5,1).Blooded(18,2,3,9,0.8f).Blooded(-2,-23,2.2f,12,0.8f); }
 public static F GCannon(F f){ f.At(-2,-4,30);
  f.Lathe(-26,34,2,x=>x<-22?9:x>29?10.6f:11.6f-(x+22)*0.07f,CastIron).Ell(-30,2,3.6f,3.6f,CastIron,2).Box(-10,2,3,23,Bronze,0.6f,1.2f).Box(14,2,2.6f,20,Bronze,0.6f,1.2f).Ell(34,2,2.8f,8.8f,Dark,1,false).Bar(-18,12,-21,19,0.6f,Rope,0.4f);
  f.Extra().Ell(39,3,6,5,OldFur,3).Poly(OldFur,1.6f,40,7,47,2.6f,40,-1).Ell(47,2.6f,1.4f,1.3f,Bald,0.8f).Ell(36,8,2.8f,3,Bald,1.4f).Ell(41.4f,4.4f,1.2f,1.2f,OldBone,0.6f).Bar(36,-1,42,-6,1.1f,OldFurD,0.8f).Extra(false);
  f.At(-2,-4); f.Poly(WoodW,2.6f,-32,-22,-4,-8,4,-12,-26,-29).Ring(0,-15,12.4f,2.6f,WoodD); for(int i=0;i<6;i++){ double a=i*1.0472; f.Bar(0,-15,11.4f*(float)Math.Cos(a),-15+11.4f*(float)Math.Sin(a),1.2f,WoodW,1);} f.Ring(0,-15,13.4f,0.9f,Rust).Ell(0,-15,3.4f,3.4f,IronB,1.6f);
  f.At(); f.Weather(25,1.2f,1.2f,0.8f); f.At(-2,-4,30).Stencil("SOLO IDA",2,2,5,InkW,0.85f,0.14f,0.3f); return f.Blooded(31,-3,4,4,0.95f).Blooded(-20,4,3,9,0.8f); }
 public static F GTorch(F f){ 
  if(f.Hand){   // en la mano: tumbado y apuntando
   f.At(-6,0).Lathe(-26,-2,0,x=>x<-22?7:x>-6?5.6f:8.6f,RedW).Box(-8,0,2.4f,17.6f,IronB,0.5f,1).Box(-21,0,2.4f,17.6f,IronB,0.5f,1).Lathe(-3,20,0,x=>x<2?4:2.2f,IronB).Lathe(19,32,0,x=>x<22?3.2f:4.6f,Brass30).Ell(32,0,1.2f,3.8f,Dark,0.6f,false).Bar(-1,-3,-4,-13,2.2f,Rubber,2).Bar(1,4,-3,8,1.2f,Rust,0.9f);
   f.At().Weather(26,1.3f,1.3f,1.2f); SkullR(f,-20,0,0.62f,-90); return f.At(-6,0).Blooded(28,1,3,6,0.85f).Blooded(-4,-9,2,9,0.8f); }
  f.At(-8,-8);
  f.Box(0,-6,22,34,RedW,6,5).Box(0,-24,24,4,IronB,1,1.4f).Box(0,4,22.6f,2.4f,IronB,0.6f,1).Box(0,13,9,6,Brass30,1.2f,2).Ring(-9,15,4,1.2f,Rust).Bar(-5,15,-3,14,1,Brass30);
  f.Bar(2,16,8,22,2,IronB,2).Bar(8,22,26,27,2,IronB,2.2f); f.At(18,19.6f,15); f.Lathe(-3,11,0,x=>x<0?3:4.2f,Brass30).Ell(11,0,1.2f,3.4f,Dark,0.6f,false); f.Poly(FireDot,2,12,3,19,1.6f,24,0,19,-1.6f,12,-3); f.Poly(GlowC,2,12,1.8f,17,0,12,-1.8f);
  f.At(-8,-8); f.Bar(-6,16,-12,24,1.6f,IronB,1.2f); f.At(); f.Weather(26,1.3f,1.3f,1.2f); SkullR(f,-8,-12,1.05f,4); f.At(-8,-8).Stencil("CARA NO",0,-19.6f,2.9f,InkW,0.9f,0.15f,0.2f); return f.Blooded(6,-3,3,6,0.85f).Blooded(-7,-16,2.4f,9,0.8f); }
 // ---- cuerpo a cuerpo ----
 public static F GBayonet(F f){ f.At(-3,-3,38);
  f.Poly(WoodW,2.8f,14,3.4f,-10,3.4f,-18,0,-36,-1,-37,-10,-27,-8.4f,-17,-4,-12,-5,12,-1.6f); f.Lathe(-10,24,3.6f,x=>1.8f,Iron30).Box(-9,1.6f,9,5,IronB,1,1.4f).Box(4,1.4f,2.4f,7.4f,Rust,0.4f,1).Box(13,1.6f,2.4f,7,Rust,0.4f,1).Ring(-8,-4.6f,3,1,IronB,170,370).Bar(-10,4,-13,8,0.9f,Steel,1.3f);
  f.Box(23,0.6f,2.6f,9,IronB,0.6f,1).Poly(Steel,1.6f,24,2.6f,42,1.6f,46,-0.4f,40,-2,24,-1.4f).Bar(26,1,41,0.4f,0.5f,IronB,0.3f,false); for(int i=0;i<4;i++) f.Bar(-29+i*1.7f,-1.4f,-28+i*1.7f,-8.6f,0.7f,Cloth,0.7f);
  f.At(); f.Weather(27,1.2f,1,1); f.At(-3,-3,38); for(int i=0;i<9;i++) f.Stencil("I",-22+i*1.4f,-3.6f+i*0.3f,2.6f,InkK,0.9f,0.14f); return f.Blooded(38,0,4.4f,4,1).Blooded(29,1,3,7,0.9f).Blooded(6,0,2,11,0.7f); }
 public static F GShovel(F f){ f.At(0,0,-48);
  f.Bar(-20,0,12,0,1.9f,WoodW,1.9f).Bar(-20,0,-29,5,1.5f,WoodD,1.4f).Bar(-20,0,-29,-5,1.5f,WoodD,1.4f).Bar(-29,6.4f,-29,-6.4f,1.7f,WoodW,1.7f).Lathe(8,17,0,x=>2.6f,IronB).Poly(Iron30,3,15,3,18,9.4f,30,9,38,0,30,-9,18,-9.4f,15,-3).Bar(18,0,33,0,1,IronB,0.4f); f.Poly(Iron30,0.6f,31,8.4f,34.6f,5,31.6f,6); for(int i=0;i<6;i++) f.Bar(-8+i*1.6f,-2.2f,-7+i*1.6f,2.2f,0.7f,Tape,0.7f);
  f.At(); f.Weather(28,1.4f,1.5f,1); f.At(0,0,-48).Stencil("RIP",24,3.4f,4.4f,InkK,0.75f,0.13f,0.35f); return f.Blooded(33,1,5,4,1).Blooded(23,-6,3.2f,7,0.9f).Blooded(-26,2,2.2f,12,0.8f); }
 public static F GProd(F f){ f.At(-2,-2,40);
  f.Lathe(-32,-6,0,x=>x<-29?4.2f:3.6f,Rubber).Box(-3,0,8,11,HazW,1.4f,2).Lathe(1,20,0,x=>2.2f,IronB); for(int i=0;i<5;i++) f.Ring(4+i*3.4f,0,3.2f,1,Bronze,-90,90); f.Box(20,0,3,10,IronB,0.8f,1.2f).Bar(20,4,32,5.4f,1.1f,Bronze,0.8f).Bar(20,-4,32,-5.4f,1.1f,Bronze,0.8f).Ell(33,5.4f,1.6f,1.6f,GlowC,0.8f).Ell(33,-5.4f,1.6f,1.6f,GlowC,0.8f);
  f.Extra().Line(33,4,30,1,GlowC,3).Line(30,1,35,-1,GlowC,3).Line(35,-1,33,-4,GlowC,3).Extra(false); for(int i=0;i<5;i++) f.Bar(-27+i*4,3.4f,-26+i*4,-3.4f,0.7f,Tape,0.7f); f.Bar(-6,-5,-18,-9,0.9f,RedW,0.9f).Bar(-18,-9,-31,-3,0.9f,RedW,0.9f);
  f.At(); f.Weather(29,1.2f,1.1f,1.2f); f.At(-2,-2,40).Stencil("220",-3,-0.6f,4.2f,InkK,0.95f,0.16f,0.2f); return f.Blooded(29,4,3,4,0.95f).Blooded(16,-2,2.6f,8,0.85f); }
 public static F GFist(F f){ f.At(0,-3);
  f.Extra().Fire(-13,2,18,30,-2).Fire(13,2,18,30,2).Fire(0,4,22,38,0).Extra(false); f.Poly(ClothD,3,-11,-32,11,-32,13,-14,-13,-14); for(int i=0;i<5;i++) f.Bar(-12,-29+i*3.4f,12,-27.4f+i*3.4f,1.5f,i%2==0?Cloth:ClothD,1.5f);
  f.Poly(OldFurD,4,-14,-14,14,-14,16,2,12,10,-13,10,-17,0); for(int i=0;i<4;i++){ float x=-11.4f+i*7.6f; f.Bar(x,8,x+0.4f,-1,3.9f,Bald,3.6f); f.Poly(OldBone,0.6f,x-1.4f,-4,x+1.8f,-4,x+0.6f,-8); } f.Bar(-15,-7,3,-9,3.9f,Bald,3.4f).Poly(OldBone,0.6f,5,-7.6f,5,-11,9.6f,-10);
  f.Bar(-15,10.6f,15,10.6f,2.4f,IronB,2.4f); foreach(float x in new[]{-11f,-3.6f,3.8f,11.4f}) f.Poly(Steel,1,x-2.2f,12,x+2.2f,12,x,18);
  f.At(); f.Weather(30,1.1f,0.8f,1); f.At(0,-3).Stencil("DOLOR",0,10,3.4f,InkW,0.9f,0.15f,0.2f); return f.Blooded(-11,15,3,4,1).Blooded(13,6,3,7,1).Blooded(-4,-2,2.6f,11,0.85f).Blooded(6,-24,2.6f,15,0.8f); }
 public static F GPlunger(F f){ f.At(0,0,42);
  f.Lathe(-34,12,0,x=>2-(x+34)*0.004f,WoodW).Poly(RedW,4,10,4,14,6,22,13,31,14,31,-14,22,-13,14,-6,10,-4).Box(31.6f,0,3.4f,29,Rubber,1.4f,1.6f).Lathe(8,13,0,x=>3.4f,IronB); f.Bar(-34,0,-39,3,0.6f,Rope,0.5f).Bar(-39,3,-36,8,0.6f,Rope,0.5f);
  f.Bar(33,9,37,8,1.4f,Meat,0.8f).Bar(33,-3,39,-4,1.7f,Meat,1).Bar(33,-10,36,-11,1.2f,Gut,0.8f); for(int i=0;i<4;i++) f.Bar(-20+i*1.7f,-2.3f,-19+i*1.7f,2.3f,0.7f,Tape,0.7f);
  f.At(); f.Weather(31,1.5f,0.9f,1.1f); f.At(0,0,42).Stencil("LAS",18.6f,1.6f,3.2f,InkW,0.85f,0.15f,0.25f).Stencil("CARAS",25,-3.4f,3.2f,InkW,0.85f,0.15f,0.25f); return f.Blooded(31,6,4,4,1).Blooded(28,-8,3.6f,8,0.95f).Blooded(0,0,2,12,0.7f); }
 public static F GBoomerang(F f){ f.At(0,8);
  f.Poly(WoodW,4,0,16,8,12,30,-22,29,-29,21,-29,2,-1,-2,-1,-21,-29,-29,-29,-30,-22,-8,12); f.Poly(Steel,1.2f,8.6f,11.4f,30.6f,-21.4f,34,-24,12,12).Poly(Steel,1.2f,-8.6f,11.4f,-30.6f,-21.4f,-34,-24,-12,12);
  for(int s=-1;s<=1;s+=2) for(int i=0;i<4;i++) f.Bar(s*(13+i*1.4f),-9-i*2.2f,s*(20+i*1.4f),-5-i*2.2f,0.9f,Cloth,0.9f); f.Ell(0,7.6f,2.2f,2.2f,IronB,1.2f); for(int s=-1;s<=1;s+=2) f.Ell(s*8,-1,1,1,IronB,0.6f).Ell(s*25,-25,1,1,IronB,0.6f);
  f.At(); f.Weather(32,1.3f,1.2f,1); f.At(0,8); for(int i=0;i<5;i++) f.Stencil("I",16+i*1.7f,-22,4.4f,InkK,0.9f,0.14f); for(int i=0;i<4;i++) f.Stencil("I",-22+i*1.7f,-22,4.4f,InkK,0.9f,0.14f); return f.Blooded(28,-19,4.4f,4,1).Blooded(-24,-14,4,8,0.95f).Blooded(-6,9,2.4f,11,0.8f); }
 // ---- explosivos ----
 public static F GCluster(F f){ f.At(0,-3);
  f.Extra(); foreach(var (x,y) in new[]{(-24f,-16f),(24f,-17f),(-1f,-26f)}) { f.Ell(x,y,7,7,CastIron,4).Box(x,y+7,4,3,IronB,0.6f,1).Bar(x,y+8,x+2,y+12,0.5f,Rope,0.4f); }
  f.Extra(false).Ell(0,3,20,20,CastIron,10).Box(0,3,41,5,IronB,0.8f,1.4f).Box(0,23,9,5,IronB,1,1.6f).Ring(0,29,4.4f,1.3f,Rust); for(int i=0;i<7;i++){ double a=i*0.5236; float c=(float)Math.Cos(a),s=(float)Math.Sin(a); f.Poly(Steel,1,20*c-1.8f*s,3+20*s+1.8f*c,20*c+1.8f*s,3+20*s-1.8f*c,26*c,3+26*s);} for(int i=0;i<6;i++) f.Ell(-16+i*6.4f,3,1,1,Steel,0.6f); 
  f.At(); f.Weather(33,1.3f,1.5f,1.1f); f.At(0,-3).Stencil("FAMILIA",0,8.4f,5,InkW,0.9f,0.15f,0.25f).Stencil("NUMEROSA",0,-5,3.8f,InkW,0.9f,0.15f,0.25f); return f.Blooded(11,14,4,4,0.95f).Blooded(-13,-3,3,8,0.85f).Blooded(23,-14,2.4f,11,0.85f); }
 public static F GBanana(F f){ f.At(0,0); var old=new M(164,130,48,0.95f).Tex(3); var oldD=new M(96,70,34).Tex(3);
  f.Ring(8,18,33,8,old,168,292).Ring(8,18,27.6f,2.2f,oldD,172,288); f.Poly(oldD,1.6f,-29,24,-22,26,-20,34,-26,36).Bar(20,-12,25,-11.6f,3,oldD,2);
  f.At(0,0); f.Bar(-12,-3,-4,-15,2.6f,WaxRed,2.6f).Bar(-7,0,1,-12,2.6f,WaxRed,2.6f).Bar(-2,3,6,-9,2.6f,WaxRed,2.6f).Bar(-14,-12,8,-1,1.3f,Tape,1.3f).Bar(-2,3,-1,10,0.5f,Rope,0.5f).Bar(-7,0,-1,10,0.5f,Rope,0.5f).Bar(-1,10,4,17,0.5f,Rope,0.4f).Extra().Fire(4.4f,17,7,11,1).Extra(false);
  foreach(var (x,y,r) in new[]{(-23f,8f,2.4f),(-19f,-6f,1.8f),(10f,-15f,2.2f),(-25f,16f,1.6f),(17f,-13f,1.4f)}) f.Ell(x,y,r,r*0.7f,oldD,0.8f,false);
  f.At(); f.Weather(34,1.3f,0,0); f.At(0,0); return f.Blooded(-22,2,3.4f,4,0.95f).Blooded(14,-13,3.2f,9,0.9f).Blooded(-24,29,2,12,0.7f); }
 public static F GKamikaze(F f)=>GKamikaze(f,false);
 /// <param name="belt">solo los cartuchos y el reloj: lo que lleva puesto encima del cuerpo</param>
 public static F GKamikaze(F f,bool belt){ f.At(0,-2);
  if(!belt) f.Poly(Cloth,3,-20,-30,20,-30,17,16,8,21,-8,21,-17,16).Bar(-9,20,-10,30,2.6f,ClothD,2.4f).Bar(9,20,10,30,2.6f,ClothD,2.4f); f.Box(0,-3,40,5,IronB,0.8f,1.2f).Box(0,-20,39,5,IronB,0.8f,1.2f); for(int i=0;i<6;i++) f.Bar(-15+i*6,-19,-15+i*6,-2,2.7f,WaxRed,2.7f); f.Box(0,-10.6f,40,3,Tape,0.4f,1);
  f.Bar(-15,0,-10,8,0.5f,RedW).Bar(-3,0,-1,8,0.5f,GlowY,0.5f).Bar(9,0,6,7,0.5f,RedW); f.Box(0,10.6f,18,9,IronB,1,1.8f).Box(0,11.6f,13,4.6f,Dark,0.4f,0.8f,false); f.Stencil("0:03",0,9.6f,4,new C32(255,60,40,255),1,0.16f,0);
  f.Extra().Bar(20,-6,28,-14,0.7f,Rubber).Bar(28,-14,27,-24,0.7f,Rubber).Box(27,-29,6,10,IronB,1.4f,1.8f).Ell(27,-23.6f,2,1.4f,GlowR,0.8f).Extra(false);
  f.At(); f.Weather(35,1.3f,1,1.1f); f.At(0,-2).Stencil("0:03",0,9.6f,4,new C32(255,70,50,255),1,0.17f,0).Ell(-1.7f,12.6f,0.5f,0.5f,GlowR,0.4f,false).Ell(-1.7f,10.4f,0.5f,0.5f,GlowR,0.4f,false); if(!belt) f.Stencil("ADIOS MAMA",0,-27.4f,3.2f,InkK,0.9f,0.15f,0.2f); return f.Blooded(-13,14,4,4,1).Blooded(13,-24,3.6f,8,0.9f).Blooded(-10,-14,2.4f,12,0.8f); }
 public static F GLimpet(F f)=>GLimpet(f,0,true,-1);
 /// <param name="left">-1 = icono; si no, los turnos que le quedan, en la pantalla</param>
 public static F GLimpet(F f,int step,bool lit,int left){ f.At(0,-1);
  for(int i=0;i<8;i++){ double a=i*0.7854+0.39+(left<0?0:(i+step)%2==0?0.13:-0.13); float c=(float)Math.Cos(a),s=(float)Math.Sin(a); f.Bar(19*c,19*s,30*c,30*s,1.7f,IronB,1.3f).Bar(30*c,30*s,33*c+3*s,33*s-3*c,1.2f,Steel,0.3f).Bar(30*c,30*s,33*c-3*s,33*s+3*c,1.2f,Steel,0.3f); }
  f.Ell(0,0,23,23,CastIron,7).Ring(0,0,17,1.6f,Rust).Ell(0,0,10.6f,10.6f,IronB,3); if(left<0) f.Ell(0,0,6,6,GlowR,3); else f.Box(0,0,17,18,Dark,1.4f,0.8f); for(int i=0;i<12;i++){ double a=i*0.5236; f.Ell(20.4f*(float)Math.Cos(a),20.4f*(float)Math.Sin(a),1.1f,1.1f,Steel,0.6f);} 
  f.At(); f.Weather(36,1.3f,1.5f,1.1f); f.At(0,-1).Stencil("TE QUIERO",0,11.4f,2.9f,InkW,0.9f,0.15f,0.2f); if(left>=0) f.Stencil(left>0?left.ToString():"?",0,0,12,lit?new C32(255,80,56,255):new C32(150,36,28,255),1,0.17f,0); return f.Blooded(12,-12,4.6f,4,0.95f).Blooded(-9,15,3,8,0.85f).Blooded(27,11,2.2f,11,0.95f); }
 public static F GFireworks(F f){ f.At(0,0,48);
  f.Bar(-38,-3,6,-3,1.1f,WoodW,1).Lathe(-16,16,0,x=>7,Carton).Box(-9,0,4,14.6f,RedW,0.3f,1).Box(9,0,4,14.6f,RedW,0.3f,1).Poly(RedW,3,15,8.6f,32,0,15,-8.6f).Lathe(-19,-15,0,x=>5.4f,IronB).Bar(-19,1,-26,5,0.6f,Rope,0.4f); for(int i=0;i<3;i++) f.Bar(-12+i*11,7,-12+i*11,-7.4f,0.6f,Rope,0.6f); foreach(var (x,y) in new[]{(20f,6f),(25f,-4f),(-1f,8f)}) f.Bar(x,y,x+3,y*1.7f,0.5f,Steel,0.3f);
  f.Extra().Fire(-27,3,8,12,-1).Extra(false).At(); f.Weather(37,1.2f,0.7f,1); f.At(0,0,48).Stencil("FELIZ",0,1,3.6f,InkK,0.9f,0.15f,0.2f).Stencil("ENTIERRO",0,-3.8f,3.1f,InkK,0.9f,0.15f,0.2f); return f.Blooded(24,1,3.6f,4,0.95f).Blooded(-13,-4,2.8f,8,0.85f); }
 public static F GHoming(F f){ f.At(-2,-2,38);
  foreach(float s in new[]{-1f,1f}) f.Poly(Rust,1.2f,-28,s*4,-34,s*14,-24,s*14,-12,s*5); f.Lathe(-32,-26,0,x=>5.4f,IronB).Lathe(-26,18,0,x=>7,GreyW).Lathe(18,33,0,x=>7*(float)Math.Sqrt(Math.Max(0.02f,1-(x-18)*(x-18)/240f)),RedW).Box(-14,0,2.6f,15,HazW,0.3f,1).Box(17,0,2,15,IronB,0.3f,1); foreach(float s in new[]{-1f,1f}) f.Poly(IronB,0.8f,6,s*6,2,s*11,11,s*6.4f);
  f.Ell(25,1,3.4f,3,Dark,1).Ell(25.6f,1.2f,2,1.8f,GlowR,1); f.Extra().Fire(-34,0,10,12,0).Extra(false).At(); f.Weather(38,1.2f,1,1.2f); f.At(-2,-2,38).Stencil("TE VEO",3,1.4f,4,InkW,0.92f,0.15f,0.25f); for(int i=0;i<4;i++) f.Stencil("I",-22+i*2,0,4,InkW,0.85f,0.13f); return f.Blooded(28,-3,3.4f,4,0.9f).Blooded(-5,-4,2.8f,9,0.85f); }
 // ---- cacharros ----
 public static F GMagnet(F f){ f.At(0,4,-14);
  f.Ring(0,4,17,6.6f,RedW,0,180).Box(-17,-5,13.2f,18,RedW,0.6f,3).Box(17,-5,13.2f,18,RedW,0.6f,3).Box(-17,-18,13.6f,9,Steel,0.6f,2.4f).Box(17,-18,13.6f,9,Steel,0.6f,2.4f);
  f.Poly(Steel,1,-22,-22,-20,-34,-17,-22).Bar(-14,-22,-10,-32,0.9f,IronB,0.4f).Bar(-10,-32,-6,-33,1.6f,WoodD,1.6f).Bar(13,-22,11,-30,0.8f,Iron30,0.8f).Ell(11,-31,2,1.2f,Iron30,0.8f).Ring(20,-26,3,1,Rust).Ring(24,-28.6f,3,1,Rust).Bar(-24,-18,-30,-25,1.4f,OldBone,1).Ell(-31,-26,1.9f,1.7f,OldBone,1);
  f.At(); f.Weather(39,1.2f,1.4f,1.3f); f.At(0,4,-14).Stencil("VEN AQUI",0,18.8f,3,InkW,0.9f,0.15f,0.25f); return f.Blooded(17,-15,4,4,0.95f).Blooded(-16,-2,3.6f,8,0.9f).Blooded(-19,-28,2,11,0.95f); }
 public static F GFan(F f){ f.At(0,5);
  f.Bar(0,-18,0,-30,2.6f,IronB,2.6f).Poly(CastIron,2,-15,-38,15,-38,11,-31,-11,-31); for(int i=0;i<3;i++){ double a=i*2.0944+0.4; float c=(float)Math.Cos(a),s=(float)Math.Sin(a); f.Poly(Steel,2.4f,3*c+2*s,3*s-2*c,19*c+8*s,19*s-8*c,21*c-3*s,21*s+3*c,3*c-3*s,3*s+3*c);} f.Ell(0,0,5,5,IronB,2.4f);
  f.Ring(0,0,24.6f,1.9f,Iron30).Ring(0,0,15,0.6f,Iron30); for(int i=0;i<10;i++){ if(i==2||i==3) continue; double a=i*0.6283; f.Bar(5*(float)Math.Cos(a),5*(float)Math.Sin(a),23.6f*(float)Math.Cos(a),23.6f*(float)Math.Sin(a),0.5f,Iron30,0.5f);} f.Bar(4,21,2,14,0.5f,Iron30,0.4f).Bar(-8,20,-12,14,0.5f,Iron30,0.4f); f.Bar(8,17,14,27,1.5f,Bald,1).Bar(14,27,19,28,0.7f,Bald,0.4f).Bar(14,27,17,32,0.7f,Bald,0.4f).Bar(14,27,13,32.6f,0.7f,Bald,0.4f);
  f.At(); f.Weather(40,1.3f,1.4f,1); f.At(0,5).Stencil("SIN MANOS",0,-36.8f,2.8f,InkW,0.9f,0.15f,0.2f); return f.Blooded(6,12,6,4,1).Blooded(-13,-6,4.4f,8,0.95f).Blooded(12,-12,3.4f,11,0.95f).Blooded(-15,17,3,14,0.9f); }
 public static F GVacuum(F f){ f.At(-4,-4);
  f.Ell(-12,-6,18,17,RedW,8).Box(-12,-22,30,5,IronB,1.6f,2).Ell(-24,-26,3.6f,3.6f,Rubber,1.6f).Ell(0,-26,3.6f,3.6f,Rubber,1.6f).Ell(-12,-5,8,8,IronB,3).Ring(-12,-5,8.6f,1.2f,Rust).Ell(-12,-5,2.4f,2.4f,Rust,1.2f).Ring(-13,7,9,1.7f,Rubber,-10,190);
  if(f.Hand){   // en la mano: la manguera, recta y hacia delante
   f.Bar(2,2,28,2,3.2f,IronB,3.2f); for(int i=0;i<6;i++) f.Bar(5+i*4,5,5+i*4,-1,0.6f,Dark,0.6f,false); f.Poly(IronB,2.4f,27,-3,27,7,40,12,40,-8); for(int i=0;i<6;i++) f.Poly(OldBone,0.6f,39.6f,-7+i*3,39.6f,-4.4f+i*3,44,-5.7f+i*3);
   f.At(); f.Weather(41,1.2f,1.1f,1.2f); SkullR(f,-16,-9,0.72f,0); return f.At(-4,-4).Blooded(36,3,4.4f,4,1).Blooded(-23,3,3.6f,8,0.9f); }
  float px=2,py=4; foreach(var (x,y) in new[]{(9f,12f),(17f,14f),(24f,9f),(28f,0f),(31f,-10f)}){ f.Bar(px,py,x,y,3.2f,IronB,3.2f); px=x; py=y;} for(int i=0;i<4;i++) f.Bar(8+i*5,9.4f+(i<2?i*1.2f:3.4f-i*1.6f),9+i*5,15.6f+(i<2?i*1.2f:3.4f-i*1.6f),0.6f,Dark,0.6f,false); f.Poly(IronB,2.4f,26,-9,36,-9,41,-22,22,-22); for(int i=0;i<6;i++) f.Poly(OldBone,0.6f,23+i*3,-21.6f,25.6f+i*3,-21.6f,24.3f+i*3,-26);
  f.Bar(26,-24,20,-29,1.2f,Bald,0.6f).Bar(20,-29,14,-28,0.6f,Bald,0.3f); f.At(); f.Weather(41,1.2f,1.1f,1.2f); f.At(-4,-4).Stencil("RESTOS",-12,-17.6f,4,InkW,0.9f,0.15f,0.25f); SkullR(f,-16,-9,0.72f,0); f.At(-4,-4); return f.Blooded(31,-19,4.4f,4,1).Blooded(-23,3,3.6f,8,0.9f).Blooded(1,-9,2.8f,11,0.85f); }
 public static F GStink(F f){ f.At(0,-6); var rot=new M(142,134,66,0.95f).Tex(3); var rotD=new M(96,92,50).Tex(3);
  f.Poly(rot,3,-31,-4,24,20,31,14,31,-2).Poly(rotD,2.4f,-31,-4,31,-2,31,-19,-31,-19); foreach(var (x,y,r) in new[]{(-8f,-11f,4f),(12f,-13f,3f),(23f,-7f,2.6f),(-22f,-13f,2.4f),(16f,8f,4f),(2f,2.4f,2.6f)}) f.Ell(x,y,r,r*0.8f,Dark,1.4f,false); foreach(var (x,y,r) in new[]{(-19f,-5f,4f),(27f,3f,4f),(5f,-18f,4.4f),(24f,-18f,3f)}) f.Ell(x,y,r,r*0.7f,Mould,1.6f);
  foreach(var (x,y,d) in new[]{(12f,-12f,1f),(16f,9f,-1f),(-8f,-10f,-1f)}) f.Bar(x,y,x+3*d,y+3,1.3f,OldBone,1.2f).Bar(x+3*d,y+3,x+6.6f*d,y+2,1.2f,OldBone,0.8f); f.Bar(-27,-19,-27,-24,0.9f,Mould,0.5f).Bar(8,-19,8,-26,1,Mould,0.5f).Bar(26,-19,26,-23,0.8f,Mould,0.5f);
  f.Extra(); foreach(var (x,y) in new[]{(-10f,16f),(6f,25f),(28f,27f),(-22f,9f)}) f.Ell(x,y,1.6f,1.2f,Dark,0.6f).Ell(x+1.6f,y+1.4f,1.7f,0.7f,Steel,0.4f); f.Poly(WoodD,1,-3,8,-1,30,1.6f,30,0,9); f.Poly(Cloth,1,0,30,17,27,16,17,1,19).Extra(false);
  f.At(); f.Weather(42,1.6f,0,0); if(!f.Hand) f.At(0,-6,-6).Stencil("NO",7,20.4f,6,InkK,0.9f,0.15f,0.2f); f.At(0,-6); return f.Blooded(-14,-15,3,4,0.8f).Blooded(22,12,3,8,0.75f); }
 public static F GGlue(F f){ f.At(0,2,16);
  f.Poly(IronB,2.4f,-24,2,-13,2,-10,-26,-24,-26); f.Box(-1,8,42,14,HazW,2.4f,3).Box(-6,17,24,5,IronB,1,1.4f).Bar(-3,2,-6,-9,1.4f,Rust,1.2f).Ring(-6,-4,7,1.3f,IronB,170,380).Lathe(20,34,7,x=>5-(x-20)*0.24f,Iron30).Box(18,8,3,16,IronB,0.6f,1).Lathe(-30,-20,9,x=>4,OldBone); for(int i=0;i<4;i++) f.Bar(-23+i*0.6f,-7-i*4,-11.6f+i*0.4f,-7-i*4,0.9f,Tape,0.9f);
  var goo=new M(188,164,84,0.88f); f.Ell(35,5,3,2.8f,goo,1.6f).Bar(35,4,33,-10,1.5f,goo,0.9f).Ell(32.6f,-13,2.6f,3.4f,goo,1.8f).Bar(26,3,25,-5,1,goo,0.6f); f.Bar(32,-13,29,-18,1,OldFur,0.7f); f.Poly(Bald,0.8f,30,-17,34,-19,28,-22,26,-18);
  f.At(); f.Weather(43,1.3f,1.2f,1.3f); f.At(0,2,16).Stencil("PARA SIEMPRE",-1,6.4f,3.5f,InkK,0.92f,0.15f,0.25f); return f.Blooded(-14,12,3.4f,4,0.9f).Blooded(15,4,2.8f,8,0.85f).Blooded(-17,-20,2.4f,11,0.8f); }
 public static F GScales(F f){ f.At(0,0);
  f.Poly(CastIron,2.4f,-17,-36,17,-36,12,-29,-12,-29).Bar(0,-29,0,24,2.4f,Bronze,1.9f).Ell(0,-12,3.6f,3,Bronze,1.6f); f.Bar(-28,14,28,24,1.7f,Bronze,1.7f).Ell(0,19,3.6f,3.6f,IronB,1.8f); SkullR(f,0,30,0.8f,0); f.At();
  void Pan(float x,float y){ f.Bar(x,y,x-8,y-22,0.5f,IronB,0.5f).Bar(x,y,x+8,y-22,0.5f,IronB,0.5f).Poly(Bronze,1.6f,x-11,y-22,x+11,y-22,x+7,y-28,x-7,y-28); } Pan(28,24); f.Poly(Meat,3,-35,-3,-31,2,-26,1,-22,3,-19,-2,-23,-8,-32,-8).Bar(-27,1,-26,6,1.5f,Gut,1.2f); Pan(-28,14); f.Ell(24,4,2.4f,2.4f,Bronze,1).Ell(29,4.4f,2.4f,2.4f,Bronze,1).Ell(27,7.4f,2.4f,2.4f,Bronze,1);
  f.Bar(-31,-14,-31,-21,0.9f,Tar,0.5f).Bar(-25,-14,-25,-18,0.8f,Tar,0.4f); f.At(); f.Weather(44,1.3f,1.1f,1); f.At(0,0).Stencil("JUSTICIA",0,-34.2f,3.4f,InkW,0.9f,0.15f,0.25f); return f.Blooded(-28,-9,5,4,1).Blooded(-30,-1,3,8,0.9f).Blooded(3,-6,2.4f,11,0.8f); }

 // ---- lo que sale suelto en la partida ----
 /// <summary>El tubo del cañón, tumbado y más gordo: por la boca asoma la rata.</summary>
 public static F GCannonTube(F f){ f.At();
  f.Lathe(-33,34,0,x=>x<-28?9+(x+33)*1.1f:x>28?17.4f:15+(x+28)*0.02f,CastIron).Ell(-36,0,3.6f,3.6f,CastIron,2).Box(-16,0,3.4f,32,Bronze,0.6f,1.2f).Box(12,0,3.4f,32.4f,Bronze,0.6f,1.2f).Ell(34,0,3,14.6f,Dark,1,false).Bar(-24,14,-27,20,0.7f,Rope,0.5f);
  f.Weather(25,1.2f,1.2f,0.8f); f.At().Stencil("SOLO IDA",-1.6f,-2.6f,6,InkW,0.85f,0.14f,0.3f); return f.Blooded(30,-6,5,4,0.95f).Blooded(-23,3,3.4f,9,0.8f); }
 public static F GCannonWheel(F f){ f.At(); f.Ring(0,0,11.4f,2.4f,WoodW); for(int i=0;i<6;i++){ double a=i*1.0472; f.Bar(0,0,10.6f*(float)Math.Cos(a),10.6f*(float)Math.Sin(a),1.1f,WoodD,0.9f);} f.Ring(0,0,13,0.9f,Rust).Ell(0,0,3.2f,3.2f,IronB,1.6f); f.Weather(12,1.2f,1.2f,0.8f); return f.Blooded(8,6,2.6f,4,0.85f); }
 public static F GCannonTrail(F f){ f.At(); f.Poly(WoodW,1.8f,-16,-8,-10,-8,16,2,13,8).Box(-13.6f,-6,5.4f,4.6f,IronB,0.8f,1.2f).Bar(2,-1.6f,-0.6f,3.4f,1,Rust,1); f.Weather(14,1.3f,1.2f,0.8f); return f.At(); }
 /// <summary>El obús del mortero, mirando a la derecha.</summary>
 public static F GShell(F f){ f.At(); foreach(float s in new[]{-1f,1f}) f.Poly(Rust,1,-33,s*3,-37,s*14,-28,s*14,-18,s*4);
  f.Lathe(-35,-14,0,x=>3.8f,IronB).Lathe(-15,33,0,x=>x<-5?3.8f+(x+15)*1.02f:x>8?14*(float)Math.Sqrt(Math.Max(0.02f,1-(x-8)*(x-8)/660f)):14,OliveW).Lathe(31,37,0,x=>3-(x-31)*0.2f,Brass30).Box(-1,0,3,28,HazW,0.3f,1);
  f.Weather(15,1.2f,1.1f,1.1f); f.At().Stencil("TOMA",11,1,6,InkW,0.92f,0.15f,0.25f); return f.Blooded(24,-3,5,5,0.95f).Blooded(-24,0,2.4f,9,0.8f); }
 /// <summary>La flecha de hueso, sola.</summary>
 public static F GArrow(F f){ f.At(-2,0); f.Bar(-24,0,28,0,1.5f,OldBone,1.4f).Poly(Rust,1.2f,26,6,39,0,26,-6,29,0).Poly(ClothD,0.8f,-24,0.4f,-31,6,-21,6,-14,0.4f).Poly(ClothD,0.8f,-24,-0.4f,-31,-6,-21,-6,-14,-0.4f); f.Weather(24,1.2f,1.2f,0.8f); return f.At(-2,0).Blooded(32,0,4,5,1).Blooded(16,0,3,9,0.8f); }
 public static F GBomblet(F f){ f.At(); f.Ell(0,-1,8,8,CastIron,4).Box(0,7.4f,4.6f,3,IronB,0.6f,1).Bar(0,8,2,11,0.6f,Rope,0.4f); f.Weather(16,1.3f,1.5f,1); return f.Blooded(3,2,2.8f,4,0.95f); }
 /// <summary>La ventosa que se queda pegada: la boca, hacia abajo.</summary>
 public static F GPlungerCup(F f){ f.At(); f.Bar(0,4,0,15,1.9f,WoodW,1.8f).Poly(RedW,3,-4,6,4,6,11,-1,13,-10,-13,-10,-11,-1).Box(0,-10.6f,28,3.2f,Rubber,1.4f,1.6f); f.Weather(31,1.5f,0.9f,1.1f); return f.At().Blooded(-5,-5,4,4,1).Blooded(8,-8,2.8f,8,0.95f); }
}}
