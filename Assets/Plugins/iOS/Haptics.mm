// ★ 手に伝わる振動（Haptics.cs から呼ぶ）。style：0＝軽い、1＝中くらい、2＝重い
#import <UIKit/UIKit.h>

extern "C" void _PikutoHaptic(int style)
{
    UIImpactFeedbackStyle s = style <= 0 ? UIImpactFeedbackStyleLight
                            : style == 1 ? UIImpactFeedbackStyleMedium
                            : UIImpactFeedbackStyleHeavy;
    UIImpactFeedbackGenerator *generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:s];
    [generator impactOccurred];
}
