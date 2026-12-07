import Foundation

/// Shared token budget for the whole town
/// 10-15 tokens per second for all systems combined (not per NPC)
final class TokenBudget {
    
    private let maxTokensPerSecond: Double = 12.0
    private var availableTokens: Double = 12.0
    private var lastUpdate: Date = Date()
    
    /// Is there enough budget for this job?
    func canAfford(tokens: Int) -> Bool {
        refill()
        return availableTokens >= Double(tokens)
    }
    
    /// Spend tokens
    @discardableResult
    func consume(tokens: Int) -> Bool {
        refill()
        guard availableTokens >= Double(tokens) else { return false }
        availableTokens -= Double(tokens)
        return true
    }
    
    /// Refill the budget based on elapsed time
    private func refill() {
        let now = Date()
        let elapsed = now.timeIntervalSince(lastUpdate)
        availableTokens = min(maxTokensPerSecond, availableTokens + elapsed * maxTokensPerSecond)
        lastUpdate = now
    }
    
    /// Automatically slow down when the device is hot (simple)
    func applyThermalThrottle(factor: Double) {
        // factor is between 0.3 and 1.0
        // To be wired to the real ThermalState in later versions
    }
}
