// 1. Import shared UI components
import Badge from "../../../Components/Badge";
import Heading from "../../../Components/Heading";
import Text from "../../../Components/Text";
// Import WelcomeSection styles
import "./WelcomeSection.css";

// Students can show their name and college, while the admin page supplies its own copy.
export default function WelcomeSection({
  student,
  greeting = "أهلا",
  description = "زمرة هي مساحتك الجامعية للتعلم والتواصل مع زملائك",
}) {
  const firstName = student?.name?.split(" ")[0];

  // 3. Render the welcome section
  return (
    <section className="welcome-section">
      <span className="welcome-accent" aria-hidden="true" />

      <div className="welcome-copy">
        {student?.college?.collegeName && (
          <Badge variant="soft" className="welcome-eyebrow">
            {student.college.collegeName}
          </Badge>
        )}

        <Heading level={2} className="welcome-title">
          {greeting}
          {firstName && <span className="welcome-name">{" "}{firstName}</span>}
        </Heading>

        <Text tone="muted" className="welcome-meta">
          {description}
        </Text>
      </div>
    </section>
  );
}
