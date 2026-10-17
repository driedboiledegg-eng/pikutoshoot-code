// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ iOS 27 で起動直後に落ちる問題の応急処置：アプリを「シーン」の仕組みに対応させる
//
// iOS 27 は、新しい Xcode で作ったアプリが UIScene（シーン）の仕組みを使っていないと起動を止める。
// Unity 2023.2 の書き出すアプリは使っていないので、ここで足す。
//   ・Info.plist にシーンの設定を足す（Assets/Editor/IosBuildPostprocess.cs）
//   ・シーンがつながった時に Unity の画面（ウィンドウ）をそのシーンに載せる
//   ・シーンの「前面に来た／裏に回った」を、Unity の今までの受け口（applicationDidBecomeActive: など）に伝える
// Unity をシーン対応の版（Unity 6 の新しい版）に上げたら、このファイルと Info.plist の処理は消す。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
#import <UIKit/UIKit.h>
#import "UnityAppController.h"

// UnityAppController.mm の中だけにある関数を使うための宣言
@interface UnityAppController (SceneSupportPrivate)
- (void)initUnityWithApplication:(UIApplication*)application;
- (UIWindowScene*)pickStartupWindowScene:(NSSet<UIScene*>*)scenes;
@end

// つながったシーン（つながるまでは nil）
static UIWindowScene* gConnectedScene = nil;

@interface SceneSupportAppController : UnityAppController
@end

@implementation SceneSupportAppController

// シーンがつながる前（起動直後の didFinishLaunching）は、Unity の初期化を待たせる。
// 画面を載せる先が無いまま作ると、大きさ0の画面になってしまうため。
- (void)initUnityWithApplication:(UIApplication*)application
{
    if ([self pickStartupWindowScene: application.connectedScenes] == nil)
        return;
    [super initUnityWithApplication: application];
}

- (UIWindowScene*)pickStartupWindowScene:(NSSet<UIScene*>*)scenes
{
    if (gConnectedScene != nil)
        return gConnectedScene;
    return [super pickStartupWindowScene: scenes];
}

@end

IMPL_APP_CONTROLLER_SUBCLASS(SceneSupportAppController)


// Info.plist の UISceneDelegateClassName で、この名前を指定する
@interface UnitySceneDelegate : UIResponder<UIWindowSceneDelegate>
@end

@implementation UnitySceneDelegate

- (UIWindow*)window
{
    return GetAppController().window;
}

- (void)setWindow:(UIWindow*)window
{
    // ウィンドウは Unity が作って持つので、ここでは受け取らない
}

- (void)scene:(UIScene*)scene willConnectToSession:(UISceneSession*)session options:(UISceneConnectionOptions*)connectionOptions
{
    if (![scene isKindOfClass: [UIWindowScene class]])
        return;
    gConnectedScene = (UIWindowScene*)scene;

    UnityAppController* controller = GetAppController();
    UIWindow* window = controller.window;
    if (window == nil)
    {
        // 起動直後に待たせておいた初期化を、ここで行う
        [controller initUnityWithApplication: [UIApplication sharedApplication]];
    }
    else if (window.windowScene != gConnectedScene)
    {
        window.windowScene = gConnectedScene;
        [window makeKeyAndVisible];
    }
}

- (void)sceneDidDisconnect:(UIScene*)scene
{
    if (scene == gConnectedScene)
        gConnectedScene = nil;
}

- (void)sceneDidBecomeActive:(UIScene*)scene
{
    [GetAppController() applicationDidBecomeActive: [UIApplication sharedApplication]];
}

- (void)sceneWillResignActive:(UIScene*)scene
{
    [GetAppController() applicationWillResignActive: [UIApplication sharedApplication]];
}

- (void)sceneWillEnterForeground:(UIScene*)scene
{
    [GetAppController() applicationWillEnterForeground: [UIApplication sharedApplication]];
}

- (void)sceneDidEnterBackground:(UIScene*)scene
{
    [GetAppController() applicationDidEnterBackground: [UIApplication sharedApplication]];
}

@end
