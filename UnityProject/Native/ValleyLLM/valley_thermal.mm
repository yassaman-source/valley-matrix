// iOS/macOS thermal state for ValleyLLM.h (0 nominal, 1 fair, 2 serious, 3 critical).
#import <Foundation/Foundation.h>
extern "C" int valley_thermal_state(void) {
    switch ([NSProcessInfo processInfo].thermalState) {
        case NSProcessInfoThermalStateNominal: return 0;
        case NSProcessInfoThermalStateFair: return 1;
        case NSProcessInfoThermalStateSerious: return 2;
        case NSProcessInfoThermalStateCritical: return 3;
    }
    return 0;
}
