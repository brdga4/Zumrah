// ==========================================
// 1. IMPORT SHARED COMPONENTS
// Import reusable React components from the shared Components folder.
// ==========================================

import { FolderOpen, MessagesSquare } from "lucide-react";
import Card from "../../../Components/Card";
import Badge from "../../../Components/Badge";
import Heading from "../../../Components/Heading";
import Button from "../../../Components/Button";
import LoadingIndicator from "../../../Components/LoadingIndicator";
import "./CourseCard.css";

// ==========================================
// 2. RECEIVE PROPS FROM HOMEPAGE
// Receive course data, enrollment status, and action functions.
// CoursesPage passes these props to CourseCard.
// ==========================================

export default function CourseCard({
  course,
  status,
  onEnroll,
  onLeave,
  onOpenChat,
  onOpenFiles,
  enrolling = false,
  disabled = false,
}) {

  return (
    <Card className={`course-card course-card-${status}`}>

      {/* ==========================================
          3. DISPLAY COURSE INFORMATION
          Show the course code, name, and enrollment status.
          Course data comes from the backend through CoursesPage.
          ========================================== */}

      <div className="course-card-top">

        <Badge variant="soft" className="course-card-code">
          {course.courseCode}
        </Badge>

        {status === "enrolled" && (
          <Badge variant="success">مسجّل</Badge>
        )}

      </div>

      <Heading level={3} className="course-card-title">
        {course.courseName}
      </Heading>


      {/* ==========================================
          4. CONDITIONAL RENDERING
          Show different buttons depending on enrollment status.
          Available courses show the enrollment button.
          Enrolled courses show chat, files, and leave actions.
          ========================================== */}

      <div className="course-card-actions">

        {status === "available" ? (

          <Button
            variant="primary"
            size="sm"
            onClick={onEnroll}
            loading={enrolling}
            disabled={disabled}
          >
            {enrolling ? (
              <span className="course-card-pending-content">
                <LoadingIndicator inline decorative />
                جارٍ التسجيل
              </span>
            ) : (
              "التسجيل في المقرر"
            )}
          </Button>

        ) : (

          <>

            {/* ==========================================
                5. HANDLE COURSE ACTIONS
                Call the functions received from CoursesPage.
                CoursesPage handles the API requests and navigation.
                ========================================== */}

            <div className="course-card-primary-actions">

              <Button variant="secondary" size="sm" onClick={onOpenChat}>
                <MessagesSquare size={16} aria-hidden="true" />
                المحادثة
              </Button>

              <Button variant="secondary" size="sm" onClick={onOpenFiles}>
                <FolderOpen size={16} aria-hidden="true" />
                الملفات
              </Button>

            </div>

            <Button
              variant="danger-text"
              size="sm"
              className="course-card-leave"
              onClick={onLeave}
              disabled={disabled}
              aria-haspopup="dialog"
            >
              مغادرة المقرر
            </Button>

          </>

        )}

      </div>

    </Card>
  );
}
