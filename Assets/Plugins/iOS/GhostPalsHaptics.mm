#import <UIKit/UIKit.h>

extern "C" void GhostPalsHaptics_Impact(int level)
{
    UIImpactFeedbackStyle style = UIImpactFeedbackStyleLight;
    if (level == 1)
    {
        style = UIImpactFeedbackStyleMedium;
    }
    else if (level >= 2)
    {
        style = UIImpactFeedbackStyleHeavy;
    }

    UIImpactFeedbackGenerator *generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:style];
    [generator prepare];
    [generator impactOccurred];
}
