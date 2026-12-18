#import <CoreGraphics/CoreGraphics.h>
#import <Foundation/Foundation.h>
#import <ImageIO/ImageIO.h>
int main() {
  @autoreleasepool {
    auto src = CGImageSourceCreateWithURL(
        (__bridge CFURLRef)
            [NSURL fileURLWithPath:@"../../Textures/misty_pines.hdr"],
        nil);
    if (!src)
      return 1;
    auto image = CGImageSourceCreateImageAtIndex(src, 0, nil);
    if (!image)
      return 1;
    auto rgb = CGColorSpaceCreateWithName(kCGColorSpaceExtendedLinearSRGB);
    auto ctx = CGBitmapContextCreate(NULL, 1024, 512, 16, 8192, rgb,
                                     kCGBitmapFloatComponents |
                                         kCGBitmapByteOrder16Little |
                                         kCGImageAlphaPremultipliedLast);
    if (!ctx)
      return 1;
    CGContextDrawImage(ctx, CGRectMake(0, 0, 1024, 512), image);
    return fwrite(CGBitmapContextGetData(ctx), 8192, 512, stdout) == 512 ? 0
                                                                         : 1;
  }
}
