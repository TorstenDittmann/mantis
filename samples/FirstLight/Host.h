#import <AppKit/AppKit.h>
#import <QuartzCore/CAMetalLayer.h>
#import <ImageIO/ImageIO.h>
#include <chrono>
static NSWindow *window;
static CAMetalLayer *layer;
static bool closing=false,stats=false;
static float orbitX=0,orbitY=0,dolly=0;
@interface FirstLightWindow : NSObject<NSWindowDelegate>
@end
@implementation FirstLightWindow
-(BOOL)windowShouldClose:(NSWindow *)sender {closing=true;return YES;}
-(BOOL)applicationShouldTerminateAfterLastWindowClosed:(NSApplication*)sender{return YES;}
@end
static FirstLightWindow *delegate;
static void createWindow(){
 [NSApplication sharedApplication];
 [NSApp setActivationPolicy:NSApplicationActivationPolicyRegular];
 NSMenu *menu=[NSMenu new];NSMenuItem *item=[NSMenuItem new];[menu addItem:item];
 NSMenu *submenu=[NSMenu new];[item setSubmenu:submenu];
 [submenu addItemWithTitle:@"Quit First Light" action:@selector(terminate:) keyEquivalent:@"q"];[NSApp setMainMenu:menu];
 [NSApp finishLaunching];
 CGFloat w=MIN(1440,NSScreen.mainScreen.visibleFrame.size.width*.87);
 NSRect bounds=NSMakeRect(0,0,w,w*H/W);
 window=[[NSWindow alloc] initWithContentRect:bounds styleMask:NSWindowStyleMaskTitled|NSWindowStyleMaskClosable|NSWindowStyleMaskMiniaturizable|NSWindowStyleMaskResizable backing:NSBackingStoreBuffered defer:NO];
 window.title=@"First Light     ·     R  Replay    Space  Pause     1–4  Scenes    5  Boots    6  Falls     Drag  Orbit     Scroll  Zoom     C  Reset     F  Full screen     P  FPS";
 window.releasedWhenClosed=NO;
 delegate=[FirstLightWindow new];window.delegate=delegate;
 window.contentAspectRatio=NSMakeSize(W,H);window.contentMinSize=NSMakeSize(640,640.*H/W);
 window.backgroundColor=NSColor.blackColor;
 layer=[CAMetalLayer layer];layer.device=dev;layer.pixelFormat=MTLPixelFormatBGRA8Unorm;
 layer.frame=window.contentView.bounds;layer.drawableSize=CGSizeMake(W,H);layer.framebufferOnly=NO;
 layer.displaySyncEnabled=NO;layer.maximumDrawableCount=3;layer.contentsGravity=kCAGravityResizeAspect;
 window.contentView.wantsLayer=YES;window.contentView.layer=layer;
 [window center];[window makeKeyAndOrderFront:nil];[NSApp activateIgnoringOtherApps:YES];
}
extern "C" int visibleWindow(){
 @autoreleasepool{
  return window.isVisible && !window.isMiniaturized && (window.occlusionState&NSWindowOcclusionStateVisible)!=0;
 }
}
extern "C" int pollInput(float *camera,double fps,int tick,double shownRate){@autoreleasepool{
 int key=0;
 for(;;){
  NSEvent *e=[NSApp nextEventMatchingMask:NSEventMaskAny untilDate:[NSDate distantPast] inMode:NSDefaultRunLoopMode dequeue:YES];
  if(!e)break;
  if(e.type==NSEventTypeKeyDown){
   if(e.isARepeat)continue;
   if(e.keyCode==53){closing=true;break;}
   NSString *s=e.charactersIgnoringModifiers.lowercaseString;
   if([s isEqual:@"q"]){closing=true;break;}
   if([s isEqual:@"f"]){[window toggleFullScreen:nil];continue;}
   if([s isEqual:@"p"]){stats=!stats;if(!stats)window.title=@"First Light     ·     R  Replay    Space  Pause     1–4  Scenes    5  Boots    6  Falls     Drag  Orbit     Scroll  Zoom     C  Reset     F  Full screen     P  FPS";continue;}
   if(s.length==1){key=[s characterAtIndex:0]; if(key=='c'||key=='r'||(key>='1'&&key<='6')) orbitX=orbitY=dolly=0;}
   continue;
  }
  if(e.type==NSEventTypeLeftMouseDragged){
   orbitX+=e.deltaX*.006;orbitY=fmax(-1.15,fmin(1.15,orbitY+e.deltaY*.005));
  }
  if(e.type==NSEventTypeScrollWheel)dolly=fmax(-2.4,fmin(1.4,dolly-e.scrollingDeltaY*(e.hasPreciseScrollingDeltas?.004:.064)));
  [NSApp sendEvent:e];
 }
 [NSApp updateWindows];
 static int shown=-100;if(stats&&(abs(tick-shown)>=15)){shown=tick;window.title=[NSString stringWithFormat:@"First Light    /    Mantis + Metal    /    %.1f rendered   %.1f presented     %d × %d     %.2fs",fps,shownRate,W,H,tick/60.];}
 camera[0]=orbitX;camera[1]=orbitY;camera[2]=dolly;
 return closing?-1:key;
}}
static id<MTLTexture> materials,forest;
static void loadMaps(){
 auto array=[MTLTextureDescriptor texture2DDescriptorWithPixelFormat:MTLPixelFormatRGBA8Unorm width:2048 height:2048 mipmapped:YES];
 array.textureType=MTLTextureType2DArray;array.arrayLength=28;array.usage=MTLTextureUsageShaderRead;
 materials=[dev newTextureWithDescriptor:array];
 int slice=0;
 for(NSString *name in @[@"bark_willow_02",@"forrest_ground_01",@"rock_face",@"metal_plate_02",@"rough_linen",@"brown_leather",@"mossy_rock",@"forest_leaves_02",@"cliff_side"])
 for(NSString *map in ([name isEqual:@"cliff_side"] ? @[@"diff",@"nor_gl",@"rough",@"ao"] : @[@"diff",@"nor_gl",@"rough"])){@autoreleasepool{
  NSURL *url=[NSURL fileURLWithPath:[NSString stringWithFormat:@"Textures/%@_%@_2k.jpg",name,map]];
  auto src=CGImageSourceCreateWithURL((__bridge CFURLRef)url,nil);
  if(!src){NSLog(@"Missing %@",url);abort();}
  auto image=CGImageSourceCreateImageAtIndex(src,0,nil);
  auto rgb=CGColorSpaceCreateDeviceRGB();
  auto ctx=CGBitmapContextCreate(NULL,2048,2048,8,8192,rgb,kCGImageAlphaNoneSkipLast);
  CGContextDrawImage(ctx,CGRectMake(0,0,2048,2048),image);
  [materials replaceRegion:MTLRegionMake2D(0,0,2048,2048) mipmapLevel:0 slice:slice++ withBytes:CGBitmapContextGetData(ctx) bytesPerRow:8192 bytesPerImage:8192*2048];
  CGContextRelease(ctx);CGColorSpaceRelease(rgb);CGImageRelease(image);CFRelease(src);
 }}
 auto src=CGImageSourceCreateWithURL((__bridge CFURLRef)[NSURL fileURLWithPath:@"Textures/misty_pines.hdr"],nil);
 auto image=CGImageSourceCreateImageAtIndex(src,0,nil);
 auto rgb=CGColorSpaceCreateWithName(kCGColorSpaceExtendedLinearSRGB);
 auto ctx=CGBitmapContextCreate(NULL,2048,1024,16,2048*8,rgb,kCGBitmapFloatComponents|kCGBitmapByteOrder16Little|kCGImageAlphaPremultipliedLast);
 if(!ctx||!image){NSLog(@"Cannot decode radiance map");abort();}
 CGContextDrawImage(ctx,CGRectMake(0,0,2048,1024),image);
 forest=[dev newTextureWithDescriptor:[MTLTextureDescriptor texture2DDescriptorWithPixelFormat:MTLPixelFormatRGBA16Float width:2048 height:1024 mipmapped:YES]];
 [forest replaceRegion:MTLRegionMake2D(0,0,2048,1024) mipmapLevel:0 withBytes:CGBitmapContextGetData(ctx) bytesPerRow:2048*8];
 CGContextRelease(ctx);CGImageRelease(image);CGColorSpaceRelease(rgb);CFRelease(src);
 auto cmd=[queue commandBuffer];auto bl=[cmd blitCommandEncoder];[bl generateMipmapsForTexture:materials];[bl generateMipmapsForTexture:forest];[bl endEncoding];[cmd commit];
}
