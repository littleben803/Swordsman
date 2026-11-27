// swift-tools-version: 6.2
import PackageDescription

let package = Package(
    name: "SwordsmanFirebaseAnalytics",
    platforms: [.macOS(.v12)],
    products: [
        .library(name: "SwordsmanFirebaseAnalytics", type: .dynamic, targets: ["SwordsmanFirebaseAnalytics"]),
    ],
    dependencies: [
        .package(url: "https://github.com/firebase/firebase-ios-sdk.git", exact: "13.2.0"),
    ],
    targets: [
        .target(
            name: "SwordsmanFirebaseAnalytics",
            dependencies: [.product(name: "FirebaseAnalyticsCore", package: "firebase-ios-sdk")],
            path: "Sources/SwordsmanFirebaseAnalytics",
            publicHeadersPath: "include",
            cSettings: [.unsafeFlags(["-fmodules", "-fcxx-modules"])],
            linkerSettings: [.unsafeFlags(["-Xlinker", "-ObjC"])])
    ]
)
