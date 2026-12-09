import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import Button from '../../Components/Button';
import InputField from '../../Components/InputField';
import SelectField from '../../Components/SelectField';
import { API_BASE_URL } from '../../config';
import {
  INVALID_EMAIL_MESSAGE,
  signupEmailError,
  UNIVERSITY_EMAIL_PLACEHOLDER,
  universityForEmail,
} from './Components/authValidation';
import './authForm.css';
import './SignupPage.css';

// Validate each signup field.
function getFieldError(field, values) {
  const value = values[field];

  switch (field) {
    case 'fullName':
      if (!value.trim()) return 'يرجى إدخال الاسم';
      if (value.trim().length < 2) {
        return 'يرجى إدخال اسم لا يقل عن حرفين';
      }
      return '';

    case 'universityEmail':
      return signupEmailError(value);

    case 'password':
      if (!value) return 'يرجى إدخال كلمة المرور';
      if (
        value.length < 8 ||
        !/[a-zA-Z\u0621-\u064A]/.test(value) ||
        !/[0-9]/.test(value)
      ) {
        return 'كلمة المرور يجب أن تكون 8 أحرف على الأقل وتحتوي على حرف ورقم';
      }
      return '';

    case 'confirmPassword':
      if (!value) return 'يرجى تأكيد كلمة المرور';
      if (value !== values.password) {
        return 'كلمتا المرور غير متطابقتين';
      }
      return '';

    case 'college':
      return value ? '' : 'يرجى اختيار الكلية';

    case 'major':
      return value ? '' : 'يرجى اختيار التخصص';

    default:
      return '';
  }
}

export default function SignupPage() {
  const navigate = useNavigate();

  const [values, setValues] = useState({
    fullName: '',
    universityEmail: '',
    password: '',
    confirmPassword: '',
    college: '',
    major: '',
  });
  // Colleges and majors from the backend
  const [collegeData, setCollegeData] = useState([]);
  const [collegeLoadError, setCollegeLoadError] = useState('');
  const [errors, setErrors] = useState({});
  const [message, setMessage] = useState('');

  // Fetch colleges and majors from the backend.
  useEffect(() => {
    async function fetchColleges() {
      try {
        const response = await fetch(`${API_BASE_URL}/api/colleges`);

        if (!response.ok) {
          throw new Error('Failed to fetch colleges');
        }

        const data = await response.json();
        const availableColleges = data.colleges.filter((college) => college.majors?.length > 0);
        setCollegeData(availableColleges);

        if (availableColleges.length === 1) {
          setValues((previous) => ({ ...previous, college: availableColleges[0].collegeId }));
        }
        if (availableColleges.length === 0) {
          setCollegeLoadError('لا توجد كليات لديها تخصصات متاحة للتسجيل');
        }
      } catch (error) {
        console.error('Error loading colleges:', error);
        setCollegeLoadError('تعذر تحميل قائمة الكليات والتخصصات');
      }
    }

    fetchColleges();
  }, []);

  const university = universityForEmail(values.universityEmail);
  const majors = collegeData.find((college) => college.collegeId === values.college)?.majors || [];

  // Update input values and reset dependent fields.
  function handleChange(event) {
    const { name, value } = event.target;

    setValues((previous) => {
      const updated = { ...previous, [name]: value };

      // Commented out for the MVP showcase so changing the email preserves academic selections.
      // if (name === 'universityEmail') {
      //   updated.college = '';
      // }
      // if (name === 'universityEmail' || name === 'college') {
      //   updated.major = '';
      // }
      if (name === 'college') {
        updated.major = '';
      }

      return updated;
    });

    setErrors((previous) => {
      const updated = { ...previous, [name]: '' };
      // Recheck the email during edits only when an error is already visible.
      if (name === 'universityEmail') {
        updated.universityEmail = previous.universityEmail ? signupEmailError(value) : '';
        // Commented out for the MVP showcase so changing the email preserves academic field errors.
        // updated.college = '';
      }
      // Commented out for the MVP showcase so only a college change clears the major error.
      // if (name === 'universityEmail' || name === 'college') {
      //   updated.major = '';
      // }
      if (name === 'college') {
        updated.major = '';
      }
      return updated;
    });

    setMessage('');
  }

  // Validate a field when the user leaves it.
  function handleBlur(event) {
    const field = event.target.name;
    const error = getFieldError(field, values);

    setErrors((previous) => ({
      ...previous,
      [field]: error,
    }));
  }

  async function handleSubmit(event) {
    event.preventDefault();
    const form = event.currentTarget;
    setMessage('');

    const fields = Object.keys(values);
    const nextErrors = {};

    fields.forEach((field) => {
      nextErrors[field] = getFieldError(field, values);
    });

    setErrors(nextErrors);

    const firstInvalid = fields.find((field) => nextErrors[field]);

    if (firstInvalid) {
      form.elements.namedItem(firstInvalid)?.focus();
      return;
    }

    const universityEmail = values.universityEmail.trim();
    try {
      const response = await fetch(`${API_BASE_URL}/api/auth/student/register`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          name: values.fullName.trim(),
          universityEmail,
          password: values.password,
          majorId: values.major,
        }),
      });

      if (!response.ok) {
        const error = response.status === 400 ? await response.json().catch(() => null) : null;
        if (error?.code === 'INVALID_EMAIL') {
          // The response applies to the submitted address, which may have been edited.
          if (form.elements.namedItem('universityEmail').value.trim() === universityEmail) {
            setErrors((previous) => ({ ...previous, universityEmail: INVALID_EMAIL_MESSAGE }));
          }
        } else {
          setMessage('تعذر إنشاء الحساب، تأكد من البيانات وحاول مجددًا');
        }
        return;
      }

      // The OTP page uses this address to complete verification.
      sessionStorage.setItem('pendingSignupEmail', universityEmail);
      navigate('/verify-email');
    } catch (error) {
      console.error('Registration failed:', error);
      setMessage('تعذر الاتصال بالخادم، حاول مجددًا');
    }
  }

  return (
    <main className="zumrah-signup" dir="rtl">
      {/* Purple welcome section */}
      <section className="auth-welcome" aria-label="مرحبًا بك في زمرة">
        <div className="auth-welcome-brand" aria-label="زُمْرَة">
          زُمْرَة
        </div>

        <div className="auth-welcome-tagline">
          زمرة مجتمع جامعي يصنعه الطلاب للطلاب
        </div>
      </section>

      {/* Signup form */}
      <section
        className="signup-panel"
        aria-label="إنشاء حساب"
      >
        <div className="signup-card">
          <h1>إنشاء حساب في زمرة</h1>

          <p className="subtitle">
            أدخل بياناتك الجامعية لإنشاء حسابك
            والانضمام إلى مجتمع زمرة
          </p>

          <form onSubmit={handleSubmit} noValidate>
            <InputField
              id="fullName"
              name="fullName"
              label="الاسم"
              autoComplete="name"
              placeholder="الاسم الكامل"
              value={values.fullName}
              onChange={handleChange}
              onBlur={handleBlur}
              error={errors.fullName}
            />

            <InputField
              id="universityEmail"
              name="universityEmail"
              label="البريد الجامعي"
              type="email"
              inputMode="email"
              autoComplete="email"
              dir="ltr"
              placeholder={UNIVERSITY_EMAIL_PLACEHOLDER}
              value={values.universityEmail}
              onChange={handleChange}
              onBlur={handleBlur}
              error={errors.universityEmail}
            />

            <div className="signup-fields-two">
              <InputField
                id="password"
                name="password"
                label="كلمة المرور"
                type="password"
                autoComplete="new-password"
                placeholder="أدخل كلمة المرور"
                value={values.password}
                onChange={handleChange}
                onBlur={handleBlur}
                error={errors.password}
              />

              <InputField
                id="confirmPassword"
                name="confirmPassword"
                label="تأكيد كلمة المرور"
                type="password"
                autoComplete="new-password"
                placeholder="أعد إدخال كلمة المرور"
                value={values.confirmPassword}
                onChange={handleChange}
                onBlur={handleBlur}
                error={errors.confirmPassword}
              />
            </div>

            {university && (
              <div className="signup-university" aria-live="polite">
                <span>الجامعة</span>
                <strong>{university}</strong>
              </div>
            )}

            <div className="signup-fields-two">
              <SelectField
                id="college"
                name="college"
                label="الكلية"
                placeholder="اختر الكلية"
                placeholderDisabled={collegeData.length === 1}
                options={collegeData.map((college) => ({
                  value: college.collegeId,
                  label: college.collegeName,
                }))}
                value={values.college}
                onChange={handleChange}
                onBlur={handleBlur}
                disabled={
                  // Commented out for the MVP showcase to allow college selection with a personal email.
                  // !university
                  collegeData.length === 0
                }
                error={collegeLoadError || errors.college}
              />

              <SelectField
                id="major"
                name="major"
                label="التخصص"
                placeholder={values.college ? 'اختر التخصص' : 'اختر الكلية أولًا'}
                placeholderDisabled={false}
                options={majors.map((major) => ({
                  value: major.majorId,
                  label: major.majorName,
                }))}
                value={values.major}
                onChange={handleChange}
                onBlur={handleBlur}
                disabled={!values.college}
                error={errors.major}
              />
            </div>

            {/* Reuse the shared Zumrah button */}
            <div className="signup-action">
              <Button type="submit" fullWidth>إنشاء الحساب</Button>
            </div>

            <div className="zumrah-field-error auth-form-error" role="alert">
              {message}
            </div>
          </form>

          <p className="account-switch">
            <span>لديك حساب بالفعل؟</span>
            <a href="/login">تسجيل الدخول</a>
          </p>
        </div>

      </section>
    </main>
  );
}
