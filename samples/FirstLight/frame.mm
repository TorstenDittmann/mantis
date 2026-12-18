#import <Metal/Metal.h>
#import <Foundation/Foundation.h>
#include <vector>
#include <atomic>
static std::atomic<unsigned> displayed(0);
extern "C" unsigned presented(){return displayed.load(std::memory_order_relaxed);}
static id<MTLDevice> dev;
static id<MTLCommandQueue> queue;
static id<MTLTexture> depth,shadowMap,normalMap,info,hdr,outp;
static id<MTLRenderPipelineState> geometry,cast,liquid;
static id<MTLComputePipelineState> light,grade,fogPass,noisePass,brightPass,blurPass;
static id<MTLTexture> field,turbulence,fogLayer,heights,fluid,airLayer,bloom[2];
static id<MTLDepthStencilState> depthTest,readOnly;
static int W,H;
#import "Host.h"
alignas(16) static float globals[72];
struct Call {int key,kind,count,copies;};
static int slot=0;
static id<MTLCommandBuffer> pending[3];
#include <simd/simd.h>
using namespace simd;
struct Buffers {
 id<MTLBuffer> v[3],i,m[3],indices[3][2];
 id<MTLBuffer> shadowIndex;
 uint32_t proxyCount=0;
 std::vector<float4> spheres;
};
static int visible(Buffers& b,int pass,int amount){
 const float4x4 mat=transpose(*(const float4x4*)(globals+(pass?0:16)));
 float4 planes[6]={mat.columns[3]+mat.columns[0],mat.columns[3]-mat.columns[0],mat.columns[3]+mat.columns[1],mat.columns[3]-mat.columns[1],mat.columns[2],mat.columns[3]-mat.columns[2]};
 for(auto &p:planes)p/=length(p.xyz);
 unsigned *dst=(unsigned*)b.indices[slot][pass].contents;
 int n=0;
 for(int j=0;j<amount;j++){
  float4 sphere=b.spheres[j];float r=sphere.w;sphere.w=1;
  // The cliff occludes the floor of the gorge throughout the forest dolly.
  if(pass&&globals[18]>7.f&&sphere.z+r < -9.f&&sphere.y+r < -4.f&&globals[17]<2.5f&&fabsf(globals[16])<4.f)continue;
  if(dot(sphere,planes[0])< -r||dot(sphere,planes[1])< -r||dot(sphere,planes[2])< -r||dot(sphere,planes[3])< -r||dot(sphere,planes[4])< -r||dot(sphere,planes[5])< -r)continue;
  dst[n++]=j;
 }
 return n;
}
static Buffers pool[2048];
static std::vector<Call> calls;
static void check(NSError* err){if(err){NSLog(@"%@",err);abort();}}
extern "C" void setup(int w,int h,int show){@autoreleasepool{
 W=w;H=h; dev=MTLCreateSystemDefaultDevice(); if(!dev){fprintf(stderr,"Metal device unavailable\n");abort();}
 queue=[dev newCommandQueue];loadMaps();if(show)createWindow();NSError* err=nil;
 auto src=[NSString stringWithContentsOfFile:@"film.metal" encoding:NSUTF8StringEncoding error:&err];check(err);
 auto lib=[dev newLibraryWithSource:src options:nil error:&err];if(!lib)check(err);
 auto texture=[&](MTLPixelFormat fmt,int w,int h,MTLTextureUsage usage,BOOL cpu=NO){
  auto desc=[MTLTextureDescriptor texture2DDescriptorWithPixelFormat:fmt width:w height:h mipmapped:NO];
  desc.usage=usage;desc.storageMode=cpu?MTLStorageModeShared:MTLStorageModePrivate;
  return [dev newTextureWithDescriptor:desc];
 };
 auto rt=MTLTextureUsageRenderTarget|MTLTextureUsageShaderRead;
 auto rw=MTLTextureUsageShaderWrite|MTLTextureUsageShaderRead;
 auto half=MTLPixelFormatRGBA16Float;
 depth=texture(MTLPixelFormatDepth32Float,w,h,rt);
 shadowMap=texture(MTLPixelFormatDepth32Float,2048,2048,rt);
 normalMap=texture(half,w,h,rt);info=texture(half,w,h,rt);
 hdr=texture(half,w,h,rw);outp=texture(MTLPixelFormatBGRA8Unorm,w,h,rw,YES);
 auto ds=[MTLDepthStencilDescriptor new]; ds.depthCompareFunction=MTLCompareFunctionLess;ds.depthWriteEnabled=YES;
 depthTest=[dev newDepthStencilStateWithDescriptor:ds];
 auto p=[MTLRenderPipelineDescriptor new];p.depthAttachmentPixelFormat=depth.pixelFormat;
 p.vertexFunction=[lib newFunctionWithName:@"cast"];
 cast=[dev newRenderPipelineStateWithDescriptor:p error:&err];if(!cast)check(err);
 p.vertexFunction=[lib newFunctionWithName:@"vertexMain"];p.fragmentFunction=[lib newFunctionWithName:@"gbuffer"];
 p.colorAttachments[0].pixelFormat=half;p.colorAttachments[1].pixelFormat=half;
 geometry=[dev newRenderPipelineStateWithDescriptor:p error:&err];if(!geometry)check(err);
 fluid=texture(half,w,h,rt);
 ds.depthWriteEnabled=NO;ds.depthCompareFunction=MTLCompareFunctionLessEqual;
 readOnly=[dev newDepthStencilStateWithDescriptor:ds];
 p.vertexFunction=[lib newFunctionWithName:@"parcel"];p.fragmentFunction=[lib newFunctionWithName:@"thickness"];
 p.colorAttachments[1].pixelFormat=MTLPixelFormatInvalid;
 auto blend=p.colorAttachments[0];blend.blendingEnabled=YES;
 blend.sourceRGBBlendFactor=blend.sourceAlphaBlendFactor=MTLBlendFactorOne;
 blend.destinationRGBBlendFactor=blend.destinationAlphaBlendFactor=MTLBlendFactorOne;
 liquid=[dev newRenderPipelineStateWithDescriptor:p error:&err];if(!liquid)check(err);
 fogLayer=texture(half,(W+1)/2,(H+1)/2,rw);
 airLayer=texture(half,(W+1)/2,(H+1)/2,rw);
 for(auto& image:bloom)image=texture(half,(W+3)/4,(H+3)/4,rw);
 brightPass=[dev newComputePipelineStateWithFunction:[lib newFunctionWithName:@"highlights"] error:&err];if(!brightPass)check(err);
 blurPass=[dev newComputePipelineStateWithFunction:[lib newFunctionWithName:@"soften"] error:&err];if(!blurPass)check(err);
 fogPass=[dev newComputePipelineStateWithFunction:[lib newFunctionWithName:@"marchSpray"] error:&err];if(!fogPass)check(err);
 noisePass=[dev newComputePipelineStateWithFunction:[lib newFunctionWithName:@"bakeEddies"] error:&err];if(!noisePass)check(err);
 light=[dev newComputePipelineStateWithFunction:[lib newFunctionWithName:@"light"] error:&err];if(!light)check(err);
 grade=[dev newComputePipelineStateWithFunction:[lib newFunctionWithName:@"grade"] error:&err];if(!grade)check(err);
}}
extern "C" void loadSpray(unsigned char* data,int x,int y,int z,float* heightMap,int size){@autoreleasepool{
 heights=[dev newTextureWithDescriptor:[MTLTextureDescriptor texture2DDescriptorWithPixelFormat:MTLPixelFormatR32Float width:size height:size mipmapped:NO]];
 [heights replaceRegion:MTLRegionMake2D(0,0,size,size) mipmapLevel:0 withBytes:heightMap bytesPerRow:size*4];
 auto desc=[MTLTextureDescriptor new];
 desc.textureType=MTLTextureType3D;desc.pixelFormat=MTLPixelFormatRGBA8Unorm;
 desc.width=x;desc.height=y;desc.depth=z;desc.usage=MTLTextureUsageShaderRead;
 field=[dev newTextureWithDescriptor:desc];
 [field replaceRegion:MTLRegionMake3D(0,0,0,x,y,z) mipmapLevel:0 slice:0 withBytes:data bytesPerRow:4*x bytesPerImage:4*x*y];
 desc.width=desc.height=desc.depth=128;
 desc.usage=MTLTextureUsageShaderRead|MTLTextureUsageShaderWrite;desc.storageMode=MTLStorageModePrivate;
 turbulence=[dev newTextureWithDescriptor:desc];
 auto cmd=[queue commandBuffer];auto encoder=[cmd computeCommandEncoder];
 [encoder setComputePipelineState:noisePass];[encoder setTexture:turbulence atIndex:0];
 [encoder dispatchThreads:MTLSizeMake(128,128,128) threadsPerThreadgroup:MTLSizeMake(8,8,4)];
 [encoder endEncoding];[cmd commit];
}}
extern "C" double gpuTime(){
 id<MTLCommandBuffer> last=pending[(slot+2)%3];
 return (last.GPUEndTime-last.GPUStartTime)*1000.;
}
extern "C" void begin(float* camera,float* lighting,float* inverse,float* soles){
 [pending[slot] waitUntilCompleted];check(pending[slot].error);
 memcpy(globals,camera,64);memcpy(globals+16,lighting,128);memcpy(globals+48,inverse,64);memcpy(globals+64,soles,32);calls.clear();
}
extern "C" void draw(int key,int kind,int count,int size,int copies,void* v,void* i,void* inst){
 auto &b=pool[key];
 if(!b.i){
  if(kind==2||kind==3||kind==4||kind==15||kind==18){
   float3 low=1e9,high=-1e9;
   for(int j=0;j<size;j++){
    float* q=(float*)v+12*j;float3 point={q[0],q[1],q[2]};low=min(low,point);high=max(high,point);
   }
   float3 center=(low+high)*.5f,halfSize=(high-low)*.5f;
   for(int j=0;j<copies;j++){
    float4x4 m;memcpy(&m,(char*)inst+80*j,64);
    // Circumscribe the actual oriented box, including non-uniform instance scales.
    auto a=m.columns[0].xyz*halfSize.x,bx=m.columns[1].xyz*halfSize.y,z=m.columns[2].xyz*halfSize.z;
    float r=sqrtf(length_squared(a)+length_squared(bx)+length_squared(z)+2*(fabsf(dot(a,bx))+fabsf(dot(a,z))+fabsf(dot(bx,z))));
    float4 sphere=m*make_float4(center,1);sphere.w=r+(kind==4&&sphere.z<-8?3.f:kind==3?(.21f*length(m.columns[1].xyz)+.08f):.18f);
    b.spheres.push_back(sphere);
   }
   for(int s=0;s<3;s++)for(int d=0;d<2;d++)b.indices[s][d]=[dev newBufferWithLength:copies*4 options:0];
  }
  // The shadow texels are ~2 cm across. For small moving leaves the projected
  // outline carries the shadow, so reuse their extremal vertices instead of
  // rasterising both faces of every closed Sculta loft into the depth map.
  if(kind==3){
   std::vector<uint32_t> outline,tri;
   for(int k=0;k<12;k++){
    float t=k*M_PI/6.f;float score=-1e9f;uint32_t idx=0;
    for(int j=0;j<size;j++){
     float *p=(float*)v+j*12;
     float value=cosf(t)*p[0]+sinf(t)*.27f*p[1];
     if(value>score){score=value;idx=j;}
    }
    if(outline.empty()||outline.back()!=idx)outline.push_back(idx);
   }
   if(outline.front()==outline.back())outline.pop_back();
   for(size_t j=2;j<outline.size();j++){
    tri.push_back(outline[0]);tri.push_back(outline[j-1]);tri.push_back(outline[j]);
   }
   b.proxyCount=uint32_t(tri.size());
   if(b.proxyCount)b.shadowIndex=[dev newBufferWithBytes:tri.data() length:tri.size()*4 options:0];
  }
  b.i=[dev newBufferWithBytes:i length:count*4 options:0];
  for(int s=0;s<3;s++){
   b.v[s]=s&&kind!=13&&kind!=14?b.v[0]:[dev newBufferWithBytes:v length:size*48 options:0];
   b.m[s]=s&&(kind<9||kind>14)?b.m[0]:[dev newBufferWithBytes:inst length:copies*80 options:0];
  }
 }else if(kind>=9&&kind<=14){
  if(kind>=13) memcpy(b.v[slot].contents,v,size*48);
  memcpy(b.m[slot].contents,inst,copies*80);
 }
 calls.push_back({key,kind,count,copies});
}
extern "C" void finish(void* data){@autoreleasepool{
 id<CAMetalDrawable> surface=nil;
 if(layer){layer.drawableSize=CGSizeMake(W,H);surface=[layer nextDrawable];if(!surface)return;}
 auto cm=[queue commandBuffer];
 for(int pass=0;pass<2;pass++){
  auto d=[MTLRenderPassDescriptor renderPassDescriptor];
  d.depthAttachment.texture=pass?depth:shadowMap; d.depthAttachment.loadAction=MTLLoadActionClear;
  d.depthAttachment.clearDepth=1; d.depthAttachment.storeAction=MTLStoreActionStore;
  if(pass)for(int i=0;i<2;i++){
   auto color=d.colorAttachments[i];color.texture=i?info:normalMap;color.loadAction=MTLLoadActionClear;color.storeAction=MTLStoreActionStore;
  }
  auto r=[cm renderCommandEncoderWithDescriptor:d];[r setRenderPipelineState:pass?geometry:cast];
  [r setDepthStencilState:depthTest];[r setVertexBytes:globals length:sizeof(globals) atIndex:0];
  if(!pass)[r setDepthBias:1.5 slopeScale:1.6 clamp:.002];
  for(auto c:calls){
   if(c.kind==8||(c.kind==7&&globals[18]<0.f))continue;
   if(globals[18]>7.f&&globals[17]<2.5f&&fabsf(globals[16])<4.f&&(c.kind==6||c.kind==8))continue;
   // The main conifer mesh already casts the distant crown shadow.
   if(!pass&&((c.kind>=5&&c.kind<=8)||c.kind>=19||(c.kind==15&&c.count<400)))continue;
   auto &b=pool[c.key];
   if(!b.spheres.empty()){
    c.copies=visible(b,pass,c.copies);if(!c.copies)continue;
    [r setVertexBuffer:b.indices[slot][pass] offset:0 atIndex:4];
   }else [r setVertexBuffer:b.i offset:0 atIndex:4];
   [r setVertexBuffer:b.v[slot] offset:0 atIndex:1];[r setVertexBuffer:b.m[slot] offset:0 atIndex:2];[r setVertexBytes:&c.kind length:4 atIndex:3];
   bool proxy=!pass&&b.proxyCount>0;
   [r drawIndexedPrimitives:MTLPrimitiveTypeTriangle indexCount:(proxy?b.proxyCount:c.count) indexType:MTLIndexTypeUInt32 indexBuffer:(proxy?b.shadowIndex:b.i) indexBufferOffset:0 instanceCount:c.copies];
  }
  [r endEncoding];
 }
 // Accumulate fluid moments against scene depth without occluding
 // neighbouring parcels. Keep all colour accumulation on the tile.
 {
  auto d=[MTLRenderPassDescriptor renderPassDescriptor];
  d.depthAttachment.texture=depth;d.depthAttachment.loadAction=MTLLoadActionLoad;
  d.depthAttachment.storeAction=MTLStoreActionStore;
  auto color=d.colorAttachments[0];color.texture=fluid;color.clearColor=MTLClearColorMake(0,0,0,0);color.loadAction=MTLLoadActionClear;color.storeAction=MTLStoreActionStore;
  auto r=[cm renderCommandEncoderWithDescriptor:d];[r setRenderPipelineState:liquid];
  [r setDepthStencilState:readOnly];[r setVertexBytes:globals length:sizeof(globals) atIndex:0];
  [r setVertexTexture:turbulence atIndex:9];
  for(auto c:calls)if(c.kind==8){
   auto &b=pool[c.key];
   [r setVertexBuffer:b.v[slot] offset:0 atIndex:1];[r setVertexBuffer:b.m[slot] offset:0 atIndex:2];
   [r drawIndexedPrimitives:MTLPrimitiveTypeTriangle indexCount:c.count indexType:MTLIndexTypeUInt32 indexBuffer:b.i indexBufferOffset:0 instanceCount:c.copies];
  }
  [r endEncoding];
 }
 for(int pass=-1;pass<2;pass++){
  if(pass==1){
   // Threshold once, then convolve horizontally and vertically.
   for(int b=0;b<3;b++){
    auto filter=[cm computeCommandEncoder];
    [filter setComputePipelineState:b?blurPass:brightPass];
    if(b==0){
     [filter setTexture:hdr atIndex:4];
     [filter setTexture:bloom[0] atIndex:14];
    }else{
     [filter setTexture:bloom[b-1] atIndex:14];
     [filter setTexture:bloom[2-b] atIndex:15];
     float2 axis=b==1?float2{1,0}:float2{0,1};
     axis*=H/806.f;
     [filter setBytes:&axis length:sizeof(axis) atIndex:1];
    }
    [filter dispatchThreads:MTLSizeMake(bloom[0].width,bloom[0].height,1) threadsPerThreadgroup:MTLSizeMake(16,8,1)];
    [filter endEncoding];
   }
  }
  auto e=[cm computeCommandEncoder];[e setComputePipelineState:pass<0?fogPass:pass?grade:light];
  if(pass==1)[e setTexture:bloom[0] atIndex:14];
  [e setTexture:fluid atIndex:12];[e setTexture:airLayer atIndex:13];
  [e setTexture:field atIndex:8];[e setTexture:turbulence atIndex:9];[e setTexture:fogLayer atIndex:10];[e setTexture:heights atIndex:11];
  [e setBytes:globals length:sizeof(globals) atIndex:0];[e setTexture:depth atIndex:0];[e setTexture:shadowMap atIndex:1];[e setTexture:normalMap atIndex:2];[e setTexture:info atIndex:3];[e setTexture:hdr atIndex:4];[e setTexture:(surface?surface.texture:outp) atIndex:5];[e setTexture:materials atIndex:6];[e setTexture:forest atIndex:7];
  [e dispatchThreads:MTLSizeMake(pass<0?(W+1)/2:W,pass<0?(H+1)/2:H,1) threadsPerThreadgroup:MTLSizeMake(16,8,1)];[e endEncoding];
 }
 if(surface){
   [surface addPresentedHandler:^(id<MTLDrawable> shown){
     if(shown.presentedTime>0)displayed.fetch_add(1,std::memory_order_relaxed);
   }];
   [cm presentDrawable:surface];
 }
 [cm commit]; pending[slot]=cm;slot=(slot+1)%3;
 if(data){
  [cm waitUntilCompleted];check(cm.error);
  [outp getBytes:data bytesPerRow:W*4 fromRegion:MTLRegionMake2D(0,0,W,H) mipmapLevel:0];
 }
}}
extern "C" void drain(){for(int j=0;j<3;j++){[pending[j] waitUntilCompleted];check(pending[j].error);}}
