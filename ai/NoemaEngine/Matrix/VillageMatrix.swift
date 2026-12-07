import Foundation

/// The living heartbeat of Valley.
/// Every 5 minutes this matrix runs a full realistic day-cycle simulation
/// for every villager + the child, using the current psychology state.
/// Designed to keep the world feeling alive without constant high token cost.
final class VillageMatrix {
    
    private let runtime: LLMRuntime
    private let psychology: ChildPsychologyTracker
    private let eventGenerator: EventGenerator
    
    private var timer: Timer?
    private let interval: TimeInterval = 5 * 60   // exactly 5 minutes
    
    /// Latest simulation result (can be observed by the game)
    private(set) var lastSimulation: VillageDaySimulation?
    
    init(runtime: LLMRuntime,
         psychology: ChildPsychologyTracker,
         eventGenerator: EventGenerator) {
        self.runtime = runtime
        self.psychology = psychology
        self.eventGenerator = eventGenerator
    }
    
    /// Start the continuous 5-minute heartbeat
    func start() {
        stop()
        // Run once immediately, then every 5 minutes
        Task { await runFullDaySimulation() }
        
        timer = Timer.scheduledTimer(withTimeInterval: interval, repeats: true) { [weak self] _ in
            Task { await self?.runFullDaySimulation() }
        }
    }
    
    func stop() {
        timer?.invalidate()
        timer = nil
    }
    
    /// Core simulation: treat the last 5 real minutes as one full in-game day
    /// for all villagers and the child.
    @MainActor
    func runFullDaySimulation() async {
        guard runtime.isReady else { return }
        
        let childSummary = psychology.exportForPrompt()
        let climate = psychology.currentClimate()
        
        let systemPrompt = """
        You are Noema, the living matrix of Valley.
        
        Every 5 real-world minutes you compress into one full realistic day for the entire village.
        
        Your task:
        - Simulate natural daily life for all villagers based on the child's recent emotional climate.
        - Generate small, organic changes, conversations, moods, and micro-events that feel like a real day passed.
        - Keep everything warm, rural, and human.
        - Never mention AI or the matrix itself.
        - Output strict JSON only.
        
        Child psychology summary:
        \(childSummary)
        Current climate: \(climate)
        """
        
        let userPrompt = """
        Simulate one complete village day (morning → night) for all residents.
        Focus on how the child's recent behavior subtly affects the whole town.
        Return JSON with this structure:
        {
          "day_summary": "short poetic overview of the day",
          "child_state": "how the child feels and acts this day",
          "villagers": [
            {
              "name": "villager name",
              "mood": "warm | quiet | concerned | joyful | tired",
              "activity": "what they did today",
              "reaction_to_child": "subtle reaction if any"
            }
          ],
          "micro_events": ["small event 1", "small event 2"],
          "suggested_game_hooks": ["hook the game can use"]
        }
        """
        
        let messages: [ChatMessage] = [
            .init(role: .system, content: systemPrompt),
            .init(role: .user, content: userPrompt)
        ]
        
        do {
            let raw = try await runtime.generate(messages: messages, maxTokens: 600, temperature: 0.7)
            
            // For now we store the raw result. Later we parse into structured model.
            let simulation = VillageDaySimulation(
                timestamp: Date(),
                rawJSON: raw,
                childClimate: climate
            )
            self.lastSimulation = simulation
            
            // Optionally trigger a lighter event from this day
            _ = try? await eventGenerator.generateEvent(preferredLanguage: "en")
            
            print("[VillageMatrix] Full day simulation completed at \(Date())")
        } catch {
            print("[VillageMatrix] Simulation failed: \(error)")
        }
    }
}

/// Result of one 5-minute → full-day compression
struct VillageDaySimulation {
    let timestamp: Date
    let rawJSON: String
    let childClimate: String
}
