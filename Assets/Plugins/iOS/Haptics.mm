// ★ 手に伝わる振動（Haptics.cs から呼ぶ）。style：0＝軽い、1＝中くらい、2＝重い
//   2026-10-25：震え続ける振動（Core Haptics の連続振動）を足した。全部の武器の溜めが満タンの間、震え続ける
#import <UIKit/UIKit.h>
#import <CoreHaptics/CoreHaptics.h>

extern "C" void _PikutoHaptic(int style)
{
    UIImpactFeedbackStyle s = style <= 0 ? UIImpactFeedbackStyleLight
                            : style == 1 ? UIImpactFeedbackStyleMedium
                            : UIImpactFeedbackStyleHeavy;
    UIImpactFeedbackGenerator *generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:s];
    [generator impactOccurred];
}

// ─── 震え続ける振動（iOS 13 以降・Taptic Engine のある iPhone）───
static id pikutoEngine = nil;   // CHHapticEngine
static id pikutoPlayer = nil;   // id<CHHapticAdvancedPatternPlayer>

extern "C" void _PikutoHapticHoldStop()
{
    if (@available(iOS 13.0, *))
    {
        if (pikutoPlayer != nil)
        {
            [(id<CHHapticAdvancedPatternPlayer>)pikutoPlayer stopAtTime:CHHapticTimeImmediate error:nil];
            pikutoPlayer = nil;
        }
    }
}

extern "C" void _PikutoHapticHoldStart(float intensity, float sharpness)
{
    if (@available(iOS 13.0, *))
    {
        if (![CHHapticEngine capabilitiesForHardware].supportsHaptics) return;
        NSError *error = nil;
        if (pikutoEngine == nil)
        {
            CHHapticEngine *engine = [[CHHapticEngine alloc] initAndReturnError:&error];
            if (error != nil || engine == nil) return;
            engine.autoShutdownEnabled = YES;
            engine.resetHandler = ^{ [(CHHapticEngine *)pikutoEngine startAndReturnError:nil]; };
            pikutoEngine = engine;
        }
        CHHapticEngine *engine = (CHHapticEngine *)pikutoEngine;
        [engine startAndReturnError:&error];
        if (error != nil) return;

        _PikutoHapticHoldStop();

        CHHapticEventParameter *i = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticIntensity value:intensity];
        CHHapticEventParameter *s = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticSharpness value:sharpness];
        CHHapticEvent *ev = [[CHHapticEvent alloc] initWithEventType:CHHapticEventTypeHapticContinuous
                                                          parameters:@[i, s] relativeTime:0 duration:30];
        CHHapticPattern *pattern = [[CHHapticPattern alloc] initWithEvents:@[ev] parameters:@[] error:&error];
        if (error != nil || pattern == nil) return;
        id<CHHapticAdvancedPatternPlayer> player = [engine createAdvancedPlayerWithPattern:pattern error:&error];
        if (error != nil || player == nil) return;
        player.loopEnabled = YES;
        [player startAtTime:CHHapticTimeImmediate error:&error];
        pikutoPlayer = player;
    }
}
