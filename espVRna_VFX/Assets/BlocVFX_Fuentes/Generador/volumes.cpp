// Campos adimensionales de uso grafico. Sin unidades fisicas ni parametros de combustible.
#include <cstdio>
#include <cstdlib>
#include <algorithm>
#include <cmath>
#include <random>
#include <vector>
#include <omp.h>
using namespace std;
struct Vec {
 float x,y,z,d,t;
 Vec operator+(Vec q)const{return {x+q.x,y+q.y,z+q.z,d+q.d,t+q.t};}
 Vec operator-(Vec q)const{return {x-q.x,y-q.y,z-q.z,d-q.d,t-q.t};}
 Vec operator*(float f)const{return {x*f,y*f,z*f,d*f,t*f};}
 float len()const{return sqrtf(x*x+y*y+z*z);}
};
Vec cross(Vec a,Vec b){return {a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z};}
constexpr int X=88,Y=108,Z=72,J=X,K=X*Y,N=X*Y*Z,R=256;
Vec u[N],v[N],w[N]; float p[N],q[N],D[N],curl[N];
constexpr int F=64;
float noise[F*F*F];
inline float sat(float a){return min(1.f,max(a,0.f));}
inline float smooth(float a){a=sat(a);return a*a*(3-2*a);}
template<typename T> inline T mix(T a,T b,float s){return a+(b-a)*s;}
inline float n(float x,float y,float z){
 x+=512;y+=512;z+=512;int i=x,j=y,k=z;x-=i;y-=j;z-=k;
 int a=i&63,b=(i+1)&63,c=(j&63)<<6,d=((j+1)&63)<<6,e=(k&63)<<12,f=((k+1)&63)<<12;
 x=x*x*(3-2*x);y=y*y*(3-2*y);z=z*z*(3-2*z);
 return mix(mix(mix(noise[a+c+e],noise[b+c+e],x),mix(noise[a+d+e],noise[b+d+e],x),y),
 mix(mix(noise[a+c+f],noise[b+c+f],x),mix(noise[a+d+f],noise[b+d+f],x),y),z);
}
inline Vec sample(float x,float y,float z){
 x=clamp(x,.001f,X-1.001f);y=clamp(y,.001f,Y-1.001f);z=clamp(z,.001f,Z-1.001f);
 int i=x,j=y,k=z;x-=i;y-=j;z-=k;Vec* a=u+i+J*j+K*k;
 return mix(mix(mix(a[0],a[1],x),mix(a[J],a[J+1],x),y),mix(mix(a[K],a[K+1],x),mix(a[K+J],a[K+J+1],x),y),z);
}
int kind; // 0 fire, 1 smoke, 2 flash
#define CELLS _Pragma("omp parallel for collapse(2) schedule(static)") for(int k=1;k<Z-1;k++)for(int j=1;j<Y-1;j++)for(int i=1;i<X-1;i++)
void update(int frame){
 float time=frame*.105f;
 CELLS{
 int h=i+j*J+k*K;Vec a=u[h];Vec b=sample(i-a.x*.5f,j-a.y*.5f,k-a.z*.5f);
 b=sample(i-b.x,j-b.y,k-b.z);
 b=b*(kind==0?.992f:kind==1?.994f:.963f);
 float x=i-X*.5f,z=k-Z*.5f,y=j-(kind==0?8:kind==1?31:48);
 float r=x*x+z*z;
 if(kind==0){
   b.y+=.18f*b.t;b.t=max(0.f,b.t*.977f-.013f);b.d*=.972f;
   b.x-=.0018f*x*b.t;b.z-=.0018f*z*b.t;
   if(y>=-4&&y<6&&r<800){
    float s=smooth((22.f-sqrtf(r))/10.f)*smooth((6.f-y)*.25f);
    float h1=n(.145f*x,time,.145f*z),h2=n(.09f*z,.13f*x,2.4f+time);
    b.t=mix(b.t,clamp(.89f+.79f*h1+.36f*h2,.17f,1.35f),s);
    b.d=b.t;b.y=mix(b.y,1.4f+1.02f*h1,s);
    b.x+=.62f*s*h2;b.z+=.73f*s*n(.19f*x,.15f*z,time+16);
   }
 }else if(kind==1){
   b.y+=.036f*b.t;b.t*=.981f;b.d*=.998f;
   if(frame<16 && r+y*y<390){
    float a1=n(.11f*x,.11f*y-time*.22f,.11f*z),a2=n(.18f*y,.16f*z,.14f*x+time);
    float s=smooth((16-sqrtf(r+y*y)+a1*5.f+a2*2.f)*.20f)*smooth((16-frame)*.15f);
    b.d=mix(b.d,1.8f+.75f*a2,s);
    b.t=mix(b.t,1.15f+.4f*a1,s);b.y=mix(b.y,1.12f+.55f*a1,s);
    b.x=mix(b.x,x*.062f+.44f*a2,s);b.z=mix(b.z,z*.062f+.4f*a1,s);
   }
 }else{
   b.d*=1.006f;b.t=max(0.f,b.t*.987f-.001f);b.y+=.032f*b.t;
   if(frame<7){
    float rad=sqrtf(r+y*y);
    float g=n(.12f*x,.12f*y,.12f*z)+n(.24f*z,.24f*x,.24f*y)*.38f;
    float s=smooth((11+g*2.7f-rad)*.33f);
    b.d=mix(b.d,1.7f+.42f*g,s);b.t=mix(b.t,1.32f+.4f*g,s);
    float out=(3.f+1.35f*g)/(rad+1);
    b.x=mix(b.x,x*out,s);b.y=mix(b.y,y*out,s);b.z=mix(b.z,z*out,s);
   }
 }
 v[h]=b;
 }
 CELLS{
 int h=i+j*J+k*K;
 Vec dx=v[h+1]-v[h-1],dy=v[h+J]-v[h-J],dz=v[h+K]-v[h-K];
 w[h]=Vec{dy.z-dz.y,dz.x-dx.z,dx.y-dy.x}*.5f;curl[h]=w[h].len();
 }
 CELLS{
 int h=i+j*J+k*K;
 Vec g={curl[h+1]-curl[h-1],curl[h+J]-curl[h-J],curl[h+K]-curl[h-K]};
 Vec f=cross(g,w[h])*((kind==0?.39f:kind==1?.40f:.43f)/(.0001f+g.len()));
 v[h]=v[h]+f*(1.f/(1.f+f.len()*1.8f));
 }
 CELLS{
 int h=i+j*J+k*K;
 D[h]=-.5f*(v[h+1].x-v[h-1].x+v[h+J].y-v[h-J].y+v[h+K].z-v[h-K].z);
 }
 for(int a=0;a<12;a++){
  float *a0=(a%2)?q:p,*a1=(a%2)?p:q;
  CELLS{
   int h=i+j*J+k*K;
   a1[h]=(a0[h+1]+a0[h-1]+a0[h+J]+a0[h-J]+a0[h+K]+a0[h-K]+D[h])*(1.f/6);
  }
 }
 CELLS{
 int h=i+j*J+k*K;
 Vec b=v[h];b.x-=.5f*(p[h+1]-p[h-1]);b.y-=.5f*(p[h+J]-p[h-J]);b.z-=.5f*(p[h+K]-p[h-K]);
 u[h]=b;
 }
}
unsigned char img[R*R*4];
void render(int fr,int step){
 float time=step*.105f,off=kind==1?min(24.f,.49f*step):0;
 // Approximate incident light integral towards upper left.
 for(int y=Y-2;y>=1;y--)
 for(int z=Z-2;z>=1;z--)for(int x=1;x<X-1;x++){
 int h=x+J*y+K*z;
 u[h].x=.3f*u[h+J-1].x+.3f*u[h+J].x+.4f*u[h+J-K].x+u[h].d;
 }
 #pragma omp parallel for schedule(dynamic,4)
 for(int j=0;j<R;j++)for(int i=0;i<R;i++){
 float x=(i+.5f)*X/R,y=(R-.5f-j)*Y/R+(kind==1?off-24:0);
 float tr=1.f,r=0,g=0,b=0;
 for(float z=1;z<Z-1&&tr>.008f;z+=1.f){
   if(y<1||y>=Y-1)continue;
   Vec a=sample(x,y,z);
   if(a.d<.002f && a.t<.01f)continue;
   float yt=y-time*(kind==0?10.f:3.f);
   float wx=n(x*.12f,yt*.088f,z*.12f+time*.21f)*2.8f;
   float wy=n(z*.15f+19,yt*.115f,x*.12f-time*.24f)*2.6f;
   float wz=n(x*.14f,z*.12f,yt*.097f+9)*2.6f;
   float detail=n((x+wx)*.31f,(yt+wy)*.28f,(z+wz)*.3f+time*.37f)+.53f*n(x*.67f,yt*.55f,z*.67f-time*.43f)+.25f*n(x*1.35f,yt*1.1f,z*1.3f+time*.65f);
   float f=kind==0?.82f:1.28f;
   a=sample(x+(wx+detail*1.24f)*f,y+(wy+detail*.87f)*f,z+wz*f);
   float den=a.d*max(.1f,1.f+detail*.81f);
   if(kind==0){
     float heat=a.t+detail*.055f+wx*.014f;
     float flame=smooth((heat-.082f)*8.f)*smooth((den-.02f)*4.3f);
     float intensity=clamp((heat-.055f)*1.44f,.0f,1.f);
     float opacity=flame*.16f;
     r+=tr*opacity*intensity;
     g+=tr*opacity*sat(intensity*intensity);
     b+=tr*opacity*sat((intensity-.52f)*2.09f);
     tr*=1.f-opacity;
   }else{
     float opacity=sat(den*(kind==1?.134f:.19f));
     float l=expf(-.25f*a.x+detail*.27f);
     float t=kind==2?smooth((a.t+detail*.14f-.045f)*1.26f):sat(a.t);
     r+=tr*opacity*(.12f+.88f*l);
     g+=tr*opacity*t;
     b+=tr*opacity*sat(den*.86f);
     tr*=1.f-opacity;
   }
 }
 float ux=(i+.5f)/R,uy=(j+.5f)/R;
 float border=smooth(min(ux,1-ux)*7.f)*smooth(min(uy,1-uy)*5.6f);
 if(kind==0)border*=smooth((y-4.f+n(x*.13f,time,0)*3.f)*.13f);
 float alpha=(1-tr)*border;
 int idx=(i+j*R)*4;
 img[idx]=sat(r/(1.00001f-tr))*255+.49f;img[idx+1]=sat(g/(1.00001f-tr))*255+.49f;
 img[idx+2]=sat(b/(1.00001f-tr))*255+.49f;img[idx+3]=sat(alpha)*255+.49f;
 }
 char filename[90];sprintf(filename,"frames/%d_%02d.raw",kind,fr);
 FILE* out=fopen(filename,"wb");if(!out){perror(filename);exit(1);}
 if(fwrite(img,1,sizeof(img),out)!=sizeof(img)){perror(filename);exit(1);}fclose(out);
}
int main(int argc,char**argv){
 if(argc!=2 || argv[1][0]<'0' || argv[1][0]>'2') return 2;
 kind=atoi(argv[1]);mt19937 rng(4421);for(auto& x:noise)x=uniform_real_distribution<float>(-1,1)(rng);
 int first=kind==0?77:kind==1?6:1;
 for(int k=0;k<first+2*64;k++){
  update(k);
  if(k>=first && (k-first)%2==0){
   // Store and restore velocity used as scratch for light.
   for(int a=0;a<N;a++)q[a]=u[a].x;
   render((k-first)/2,k);
   for(int a=0;a<N;a++)u[a].x=q[a];
  }
 }
}
