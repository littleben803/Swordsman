#pragma once

#ifdef __cplusplus
extern "C" {
#endif

void SwordsmanAnalyticsInitialize(void);
void SwordsmanAnalyticsLogEvent(const char *name);
void SwordsmanAnalyticsLogEventWithValue(const char *name, const char *key, const char *value);

#ifdef __cplusplus
}
#endif
