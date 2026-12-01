#import <UIKit/UIKit.h>
#import "Unity/UnityInterface.h"

extern "C" float SwordsmanIPhoneViewWidthPoints()
{
    UIView *view = UnityGetGLView();
    return view.traitCollection.userInterfaceIdiom == UIUserInterfaceIdiomPhone
        ? (float)CGRectGetWidth(view.bounds) : 0.0f;
}
