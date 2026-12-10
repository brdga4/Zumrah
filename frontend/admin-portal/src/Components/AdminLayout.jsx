import { Fragment, useEffect, useState } from 'react';
import { Outlet, useLocation, useNavigate } from 'react-router-dom';
import {
  BookOpen,
  Building2,
  FileCheck2,
  Flag,
  LayoutDashboard,
  Link2,
} from 'lucide-react';
import SelectField from '@student/Components/SelectField';
import './AdminUniversityScope.css';
import UniversityManagementPage from '../Features/Universities/UniversityManagementPage';
import { getAdminUniversities } from '../Features/Universities/universityApi';
import PlatformLayout from '@student/Components/Platform/PlatformLayout';

const adminItems = [
  {
    id: 'dashboard',
    label: 'لوحة التحكم',
    href: '/dashboard',
    icon: LayoutDashboard,
  },
  {
    id: 'colleges',
    label: 'الكليات',
    href: '/academics/colleges',
    icon: Building2,
  },
  {
    id: 'courses',
    label: 'المقررات',
    href: '/academics/courses',
    icon: BookOpen,
  },
  {
    id: 'course-assignments',
    label: 'إسناد المقررات',
    href: '/academics/course-assignments',
    icon: Link2,
  },
  {
    id: 'files',
    label: 'مراجعة الملفات',
    href: '/moderation/files',
    icon: FileCheck2,
  },
  {
    id: 'reports',
    label: 'بلاغات الرسائل',
    href: '/moderation/reports',
    icon: Flag,
  },
];

export default function AdminLayout() {
  const navigate = useNavigate();
  const location = useLocation();

  const [isSuperAdmin] = useState(() => {
    try { return JSON.parse(localStorage.getItem('admin'))?.isSuperAdmin === true; }
    catch { return false; }
  });
  const [scope, setScope] = useState(() => sessionStorage.getItem('adminUniversityScope') || '');
  const [universities, setUniversities] = useState(null);
  const [catalogRevision, setCatalogRevision] = useState(0);
  const items = isSuperAdmin ? [...adminItems, {
    id: 'universities', label: 'إدارة الجامعات', href: '/universities', icon: Building2,
  }] : adminItems;
  const isManagementPage = location.pathname === '/universities';

  useEffect(() => {
    if (!isSuperAdmin) return undefined;
    let active = true;
    getAdminUniversities()
      .then((items) => { if (active) setUniversities({ items }); })
      .catch(() => { if (active) setUniversities({ items: [], error: 'تعذر تحميل نطاقات الجامعات' }); });
    return () => { active = false; };
  }, [isSuperAdmin, catalogRevision]);

  function changeScope(value) {
    if (value) sessionStorage.setItem('adminUniversityScope', value);
    else sessionStorage.removeItem('adminUniversityScope');
    setScope(value);
  }

  const activeItem =
    items.find((item) => item.href === location.pathname)?.id;

  function handleLogout() {
    localStorage.removeItem('accessToken');
    localStorage.removeItem('admin');
    sessionStorage.removeItem('adminUniversityScope');

    navigate('/login', { replace: true });
  }

  return (
    <PlatformLayout
      active={activeItem}
      sidebarProps={{
        items,
        brandHref: '/dashboard',
        brandId: 'dashboard',
        onLogout: handleLogout,
      }}
    >
      {isManagementPage
        ? (isSuperAdmin ? <UniversityManagementPage onUniversitiesChanged={() => setCatalogRevision((value) => value + 1)} />
          : <p role="alert">هذه الصفحة مخصصة لمدير المنصة.</p>)
        : (
          <>
            {isSuperAdmin && (
              <div className="admin-university-scope">
                <SelectField id="admin-university-scope" label="نطاق الجامعة" wrapValue
                  placeholder="اختر الجامعة"
                  options={(universities?.items || []).map((item) => ({
                    value: item.universityId,
                    label: `${item.universityName}${item.isActive ? '' : ' (غير مفعّلة)'}`,
                  }))}
                  value={scope} onChange={(event) => changeScope(event.target.value)}
                  disabled={!universities?.items.length} error={universities?.error} />
              </div>
            )}
            <Fragment key={scope}><Outlet /></Fragment>
          </>
        )}
    </PlatformLayout>
  );
}
