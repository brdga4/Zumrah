import { BookOpen, ChevronDown, FolderOpen, Mail, MessageCircle, MessagesSquare } from "lucide-react";
import { Link } from "react-router-dom";
import Card from "../../Components/Card";
import Heading from "../../Components/Heading";
import Logo from "../../Components/Logo";
import Text from "../../Components/Text";
import linkedinIcon from "./assets/linkedin.svg";
import "../../Components/Button.css";
import "./LandingPage.css";

const sectionLinks = [
  { href: "#landing-about", label: "عن زمرة" },
  { href: "#landing-team", label: "فريق زمرة" },
  { href: "#landing-faq", label: "أسئلة" },
];

const features = [
  {
    Icon: BookOpen,
    title: "المقررات الدراسية",
    description: "انضم إلى مقررات تخصصك وتواصل مع زملائك",
  },
  {
    Icon: MessageCircle,
    title: "المحادثات الجامعية",
    description: "ناقش مقرراتك وتبادل المعرفة مع طلاب تخصصك",
  },
  {
    Icon: FolderOpen,
    title: "الملفات الدراسية",
    description: "شارك الملفات واستفد من المصادر الدراسية المتاحة في مقرراتك",
  },
];

const team = [
  {
    name: "باسم طاشكندي",
    role: "Project Manager & Backend Developer",
    githubUrl: "https://github.com/brdga4",
    linkedinUrl: "https://www.linkedin.com/in/basem-tashkandi-93b7183b1/",
  },
  {
    name: "محمد الدوسري",
    role: "Backend Developer",
    githubUrl: "https://github.com/m7v-r",
    linkedinUrl: "https://www.linkedin.com/in/mohammed-saeed-aldosary-b83b84381/",
  },
  {
    name: "أحمد الشهراني",
    role: "Frontend Developer",
    githubUrl: "https://github.com/AhmedAlshahrani1",
    linkedinUrl: "https://www.linkedin.com/in/ahmed-alshahrani-35275138a/",
  },
  { name: "علي الصياح", role: "Frontend Developer", githubUrl: "https://github.com/Bro-coder01" },
];

const faqItems = [
  {
    question: "ما هي زمرة؟",
    answer: "زمرة تعني جماعة من الناس يجمعهم هدف مشترك، وهي منصة جامعية تجمع الطلاب حول مقرراتهم وتسهّل عليهم التواصل وتبادل المعرفة ومشاركة الملفات الدراسية",
  },
  {
    question: "من يستطيع التسجيل في زمرة؟",
    answer: "زمرة متاحة حاليًا لطلاب جامعة الملك سعود باستخدام بريدهم الجامعي",
  },
  {
    question: "كيف أنضم إلى المقررات الدراسية؟",
    answer: "يمكنك استكشاف المقررات المتاحة لتخصصك والانضمام إليها",
  },
  {
    question: "هل يمكنني مشاركة الملفات الدراسية؟",
    answer: "نعم، يمكنك رفع الملفات الدراسية ومشاركتها مع زملائك من خلال صفحة ملفات المقرر، وتظهر الملفات بعد موافقة الإدارة",
  },
  {
    question: "ماذا يحدث عند تغيير تخصصي؟",
    answer: "يتم إلغاء تسجيلك في جميع مقرراتك الحالية",
  },
];

export default function LandingPage() {
  return (
    <div className="landing-page" lang="ar" dir="rtl">
      <a href="#landing-main" className="landing-skip-link">انتقل إلى المحتوى</a>

      <header className="landing-header">
        <div className="landing-container landing-header-content">
          <Logo className="landing-header-logo" />
          <nav className="landing-actions landing-header-actions" aria-label="روابط الحساب">
            <Link className="landing-auth-link" to="/login">تسجيل الدخول</Link>
            <Link className="landing-action landing-desktop-action zumrah-button zumrah-button--primary zumrah-button--sm" to="/signup">
              إنشاء حساب
            </Link>
          </nav>
          <nav className="landing-section-links" aria-label="أقسام الصفحة">
            {sectionLinks.map(({ href, label }) => <a key={href} href={href}>{label}</a>)}
          </nav>
        </div>
      </header>

      <main id="landing-main" tabIndex={-1}>
        {/* The lightweight cover frames the introduction. */}
        <section className="landing-hero" aria-labelledby="landing-title">
          <div className="landing-container landing-hero-content">
            <div className="landing-hero-art" aria-hidden="true">
              <span className="landing-hero-mark"><MessagesSquare /></span>
              <span className="landing-hero-mark"><BookOpen /></span>
            </div>
            <Heading level={1} id="landing-title" className="landing-title">
              <span>مجتمعك الجامعي</span>{" "}
              <span>في مكان واحد</span>
            </Heading>
            <Text tone="muted" className="landing-description">
              تواصل مع طلاب جامعتك وانضم إلى مقرراتك وشارك المعرفة والملفات الدراسية مع زملائك
            </Text>
            <div className="landing-actions">
              <Link className="landing-action zumrah-button zumrah-button--primary zumrah-button--md" to="/signup">
                انضم إلى زمرة
              </Link>
              <Link className="landing-action landing-desktop-action zumrah-button zumrah-button--secondary zumrah-button--md" to="/login">
                تسجيل الدخول
              </Link>
            </div>
          </div>
        </section>

        <section className="landing-container landing-intro" id="landing-about" aria-labelledby="landing-about-title">
          <Heading level={2} id="landing-about-title" className="landing-section-title">عن زمرة</Heading>
          <Text tone="muted" className="landing-description">
            زمرة هي مساحة جامعية تجمعك بزملاء تخصصك وتسهّل عليك التواصل وتبادل المعرفة ومشاركة الملفات الدراسية
          </Text>
        </section>

        <section className="landing-container landing-features" id="landing-features" aria-labelledby="landing-features-title">
          <Heading level={2} id="landing-features-title" className="landing-section-title">
            مقرراتك وملفاتك وزملاؤك في مكان واحد
          </Heading>
          <ul className="landing-feature-list" role="list">
            {features.map(({ Icon, title, description }) => (
              <li key={title}>
                <Card className="landing-feature">
                  <span className="landing-feature-icon"><Icon size={24} aria-hidden="true" /></span>
                  <Heading level={3} className="landing-feature-title">{title}</Heading>
                  <Text tone="muted" size="small">{description}</Text>
                </Card>
              </li>
            ))}
          </ul>
        </section>

        <div className="landing-project">
          <div className="landing-container">
            <section className="landing-story" aria-labelledby="landing-story-title">
              <Heading level={2} id="landing-story-title" className="landing-section-title">قصة زمرة</Heading>
              <Text tone="muted" className="landing-description">
                من تشتّت مجموعات المحادثات وصعوبة الوصول إلى الملفات الدراسية، جاءت فكرة زمرة لبناء مجتمع جامعي يجمع الطلاب في مكان واحد
              </Text>
              <Text tone="muted" className="landing-description landing-story-origin">
                بدأت رحلتنا كمشروع تخرج ضمن معسكر هولبرتون بأكاديمية طويق
              </Text>
            </section>

            <section className="landing-team" id="landing-team" aria-labelledby="landing-team-title">
              <Heading level={2} id="landing-team-title" className="landing-section-title">فريق زمرة</Heading>
              <ul className="landing-team-list" role="list">
                {team.map(({ name, role, linkedinUrl, githubUrl }) => (
                  <li key={name}>
                    <Card className="landing-member">
                      <Heading level={3} className="landing-member-name">{name}</Heading>
                      <Text tone="muted" lang="en" dir="ltr">{role}</Text>
                      <div className="landing-member-links" dir="ltr">
                        <a href={githubUrl} aria-label={`GitHub ${name}`}>
                          <svg width="20" height="20" aria-hidden="true"><use href="/icons.svg#github-icon" /></svg>
                        </a>
                        {linkedinUrl ? (
                          <a href={linkedinUrl} aria-label={`LinkedIn ${name}`}>
                            <img src={linkedinIcon} width="20" height="20" alt="" />
                          </a>
                        ) : (
                          /* Keep the same icon layout when a team member has no account. */
                          <span className="landing-member-placeholder" role="img" aria-label={`لا يوجد حساب LinkedIn لدى ${name}`}>
                            <img src={linkedinIcon} width="20" height="20" alt="" />
                          </span>
                        )}
                      </div>
                    </Card>
                  </li>
                ))}
              </ul>
            </section>
          </div>
        </div>

        <section className="landing-container landing-faq" id="landing-faq" aria-labelledby="landing-faq-title">
          <Heading level={2} id="landing-faq-title" className="landing-section-title">أسئلة</Heading>
          <div className="landing-faq-list">
            {faqItems.map(({ question, answer }) => (
              <details key={question} className="card">
                <summary>
                  {question}
                  <ChevronDown size={20} aria-hidden="true" />
                </summary>
                <Text tone="muted" className="landing-description">{answer}</Text>
              </details>
            ))}
          </div>
        </section>
      </main>

      <footer className="landing-footer">
        <div className="landing-container landing-footer-content">
          <div>
            <Logo tone="inverse" />
            <Text>مجتمع جامعي يصنعه الطلاب للطلاب</Text>
          </div>
          <section className="landing-footer-contact" aria-labelledby="landing-contact-title">
            <Heading level={2} id="landing-contact-title">تواصل معنا</Heading>
            <div className="landing-contact-channels">
              {/* Keep email and LinkedIn display-only until those channels are active. */}
              <span className="landing-contact-email" dir="ltr">
                <Mail size={20} aria-hidden="true" />
                contact@zumrah.tech
              </span>
              <img src={linkedinIcon} width="20" height="20" alt="صفحة زمرة على LinkedIn قيد الإعداد" />
              <a href="https://github.com/brdga4/Zumrah" aria-label="مستودع زمرة على GitHub">
                <svg width="20" height="20" aria-hidden="true"><use href="/icons.svg#github-icon" /></svg>
              </a>
            </div>
          </section>
        </div>
      </footer>
    </div>
  );
}
